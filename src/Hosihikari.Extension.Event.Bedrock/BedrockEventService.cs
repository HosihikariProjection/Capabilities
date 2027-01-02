using System.Numerics;
using System.Text;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The event capability over the self-hosted carrier's hooks.</summary>
/// <remarks>
/// join, leave, chat, block, interaction, command, death, drop, pickup, entity spawn/remove,
/// explosion, knockback, teleport, block cook, piston, leaves-decay, chunk, weather, thunder,
/// server-command and server-load events publish the
/// matching contracts; cancellable
/// contracts write the shim's cancel action back, and chat and command replacements travel
/// through the shim's rewrite buffer. A replaced teleport destination is written back to the
/// shim's teleport coordinates. Drop and pickup carry the item metadata and slot hint the bridge
/// reported. The server-command contract carries the shim's console sender name (normally
/// <c>Server</c>), and the server-load contract always reports <see cref="ServerLoadType.Startup"/>
/// because the shim fires once after startup completes. Events dispatch synchronously on the
/// server thread, inside the native handler, so handlers must not block and the player view is
/// only valid for the callback. A rewrite that would not fit the shim's buffer falls back to the
/// original text instead of being truncated.
/// </remarks>
internal sealed class BedrockEventService
{
    private readonly IBedrockEventBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private int _running;
    private int _stopped;

    internal BedrockEventService(IBedrockEventBridge bridge, IEventBus bus, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _log = log;
    }

    /// <summary>Attaches the native hooks and marks the capability available on success.</summary>
    /// <exception cref="InvalidOperationException">The hooks could not be installed.</exception>
    internal void Start()
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _stopped) != 0)
            {
                throw new InvalidOperationException("The event service has been stopped.");
            }

            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                throw new InvalidOperationException("The event service is already started.");
            }
        }

        var result = _bridge.Attach(OnEvent);
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            throw new InvalidOperationException(
                $"The event hooks could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }

        EventExtension.MarkAvailable();
    }

    /// <summary>Removes the hooks; idempotent.</summary>
    internal void Stop()
    {
        bool detach;
        lock (_gate)
        {
            detach = Interlocked.Exchange(ref _stopped, 1) == 0;
        }

        if (!detach)
        {
            return;
        }

        Volatile.Write(ref _running, 0);
        _bridge.Detach();
    }

    private void OnEvent(BedrockEvent source)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        try
        {
            switch (source.Kind)
            {
                case BedrockEventKind.Join:
                    _bus.Publish(new PlayerJoinEvent(new BedrockPlayerView(source)));
                    break;
                case BedrockEventKind.Leave:
                    _bus.Publish(new PlayerLeaveEvent(new BedrockPlayerView(source)));
                    break;
                case BedrockEventKind.Chat:
                    DispatchChat(source);
                    break;
                case BedrockEventKind.BlockBreak:
                    DispatchBlockBreak(source);
                    break;
                case BedrockEventKind.BlockPlace:
                    DispatchBlockPlace(source);
                    break;
                case BedrockEventKind.PlayerInteract:
                    DispatchPlayerInteract(source);
                    break;
                case BedrockEventKind.PlayerCommand:
                    DispatchPlayerCommand(source);
                    break;
                case BedrockEventKind.EntityDeath:
                    DispatchEntityDeath(source);
                    break;
                case BedrockEventKind.PlayerDropItem:
                    DispatchPlayerDropItem(source);
                    break;
                case BedrockEventKind.PlayerPickupItem:
                    DispatchPlayerPickupItem(source);
                    break;
                case BedrockEventKind.EntitySpawn:
                    DispatchEntitySpawn(source);
                    break;
                case BedrockEventKind.EntityRemove:
                    DispatchEntityRemove(source);
                    break;
                case BedrockEventKind.EntityExplode:
                    DispatchEntityExplode(source);
                    break;
                case BedrockEventKind.BlockExplode:
                    DispatchBlockExplode(source);
                    break;
                case BedrockEventKind.EntityKnockback:
                    DispatchEntityKnockback(source);
                    break;
                case BedrockEventKind.EntityTeleport:
                    DispatchEntityTeleport(source);
                    break;
                case BedrockEventKind.BlockCook:
                    DispatchBlockCook(source);
                    break;
                case BedrockEventKind.BlockPistonExtend:
                    DispatchBlockPistonExtend(source);
                    break;
                case BedrockEventKind.BlockPistonRetract:
                    DispatchBlockPistonRetract(source);
                    break;
                case BedrockEventKind.LeavesDecay:
                    DispatchLeavesDecay(source);
                    break;
                case BedrockEventKind.ChunkLoad:
                    _bus.Publish(new ChunkLoadEvent(source.World, source.X, source.Z));
                    break;
                case BedrockEventKind.ChunkUnload:
                    _bus.Publish(new ChunkUnloadEvent(source.World, source.X, source.Z));
                    break;
                case BedrockEventKind.WeatherChange:
                    DispatchWeatherChange(source);
                    break;
                case BedrockEventKind.ThunderChange:
                    DispatchThunderChange(source);
                    break;
                case BedrockEventKind.ServerCommand:
                    DispatchServerCommand(source);
                    break;
                case BedrockEventKind.ServerLoad:
                    _bus.Publish(new ServerLoadEvent(ServerLoadType.Startup));
                    break;
                default:
                    _log($"An unknown event kind was received: {(int)source.Kind}.");
                    break;
            }
        }
        catch (Exception exception)
        {
            _log($"A player event handler threw: {exception}");
        }
    }

    private void DispatchChat(BedrockEvent source)
    {
        var contract = new PlayerChatEvent(new BedrockPlayerView(source), source.Message);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
            return;
        }

        if (string.Equals(contract.Message, source.Message, StringComparison.Ordinal))
        {
            return;
        }

        var bytes = Encoding.UTF8.GetByteCount(contract.Message);
        if (bytes == 0 || bytes > source.RewriteCapacity)
        {
            _log(
                $"A chat rewrite of {bytes} bytes was refused (capacity {source.RewriteCapacity}); the original message is kept."
            );
            return;
        }

        source.RewrittenMessage = contract.Message;
    }

    private void DispatchBlockBreak(BedrockEvent source)
    {
        var contract = new BlockBreakEvent(
            new BedrockPlayerView(source),
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            ReadBlockStates(source.BlockStates),
            source.ItemType.Length > 0,
            source.ItemType
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchBlockPlace(BedrockEvent source)
    {
        var contract = new BlockPlaceEvent(
            new BedrockPlayerView(source),
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            ReadBlockStates(source.BlockStates),
            source.ItemType.Length > 0,
            source.ItemType,
            ReadPlaceSnapshot(
                source.ReplacedX,
                source.ReplacedY,
                source.ReplacedZ,
                source.ReplacedBlockType,
                source.ReplacedBlockStates
            ),
            ReadPlaceSnapshot(
                source.AgainstX,
                source.AgainstY,
                source.AgainstZ,
                source.AgainstBlockType,
                source.AgainstBlockStates
            )
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchPlayerInteract(BedrockEvent source)
    {
        if (!BedrockEventPayload.TryMapInteractAction(source.InteractAction, out var action))
        {
            _log($"An unknown interaction action was received: {source.InteractAction}.");
            return;
        }

        var player = new BedrockPlayerView(source);
        var hasItem = source.ItemType.Length > 0;
        PlayerInteractEvent contract;
        if (source.HasBlock)
        {
            Vector3? clickedPosition = source.HasClickedPosition
                ? new Vector3(source.ClickedX, source.ClickedY, source.ClickedZ)
                : null;
            contract = new PlayerInteractEvent(
                player,
                action,
                source.World,
                source.X,
                source.Y,
                source.Z,
                source.BlockType,
                ReadBlockStates(source.BlockStates),
                MapFace(source.Face),
                clickedPosition,
                hasItem,
                source.ItemType
            );
        }
        else
        {
            contract = new PlayerInteractEvent(
                player,
                action,
                source.World,
                hasItem,
                source.ItemType
            );
        }

        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchPlayerCommand(BedrockEvent source)
    {
        var contract = new PlayerCommandEvent(new BedrockPlayerView(source), source.Command);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
            return;
        }

        StageCommandRewrite(source, contract.Command);
    }

    private void DispatchServerCommand(BedrockEvent source)
    {
        var contract = new ServerCommandEvent(source.Name, source.Command);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
            return;
        }

        StageCommandRewrite(source, contract.Command);
    }

    private void StageCommandRewrite(BedrockEvent source, string replacement)
    {
        if (string.Equals(replacement, source.Command, StringComparison.Ordinal))
        {
            return;
        }

        var bytes = Encoding.UTF8.GetByteCount(replacement);
        if (bytes == 0 || bytes > source.RewriteCapacity)
        {
            _log(
                $"A command rewrite of {bytes} bytes was refused (capacity {source.RewriteCapacity}); the original command is kept."
            );
            return;
        }

        source.RewrittenCommand = replacement;
    }

    private void DispatchEntityDeath(BedrockEvent source)
    {
        var player = source.IsPlayer ? new BedrockPlayerView(source) : null;
        var killer =
            source.Killer == 0
                ? null
                : new BedrockPlayerView(source.Killer, source.KillerName, source.KillerXuid);
        _bus.Publish(
            new EntityDeathEvent(
                source.EntityType,
                player,
                killer,
                source.DamageType,
                source.World,
                source.X,
                source.Y,
                source.Z,
                source.KillerEntityType,
                source.KillerEntityId,
                source.IsPlayer ? source.DeathMessage : string.Empty,
                source.IsPlayer
                    ? ReadDeathMessageParameters(source.DeathMessageParameters)
                    : Array.Empty<string>()
            )
        );
    }

    private IReadOnlyList<string> ReadDeathMessageParameters(string parameters)
    {
        if (BedrockEventPayload.TryParseStringArray(parameters, out var parsed))
        {
            return parsed;
        }

        _log("A death message parameter payload could not be parsed; the event carries no parameters.");
        return Array.Empty<string>();
    }

    private void DispatchPlayerDropItem(BedrockEvent source)
    {
        var meta = ReadItemMeta(source);
        var slot = source.ItemSlot >= 0 ? source.ItemSlot : -1;
        var contract = new PlayerDropItemEvent(
            new BedrockPlayerView(source),
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.ItemType,
            source.Amount,
            meta,
            slot
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchPlayerPickupItem(BedrockEvent source)
    {
        var meta = ReadItemMeta(source);
        // The shim's favored slot is a destination hint, not the final slot.
        var slot = source.ItemSlot >= 0 ? source.ItemSlot : -1;
        var contract = new PlayerPickupItemEvent(
            new BedrockPlayerView(source),
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.ItemType,
            source.Amount,
            meta,
            slot
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchEntitySpawn(BedrockEvent source)
    {
        var contract = new EntitySpawnEvent(
            source.EntityType,
            source.EntityId,
            source.World,
            source.X,
            source.Y,
            source.Z
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchEntityRemove(BedrockEvent source) =>
        _bus.Publish(
            new EntityRemoveEvent(
                source.EntityType,
                source.EntityId,
                source.World,
                source.X,
                source.Y,
                source.Z
            )
        );

    private void DispatchEntityExplode(BedrockEvent source)
    {
        var contract = new EntityExplodeEvent(
            source.EntityType,
            source.EntityId,
            source.World,
            source.X,
            source.Y,
            source.Z
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchBlockExplode(BedrockEvent source)
    {
        var contract = new BlockExplodeEvent(
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            ReadBlockStates(source.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchBlockCook(BedrockEvent source)
    {
        var contract = new BlockCookEvent(
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            ReadBlockStates(source.BlockStates),
            source.SourceItemType,
            source.SourceAmount,
            source.ResultItemType,
            source.ResultAmount
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchBlockPistonExtend(BedrockEvent source)
    {
        var contract = new BlockPistonExtendEvent(
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            MapFace(source.Direction),
            ReadBlockStates(source.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchBlockPistonRetract(BedrockEvent source)
    {
        var contract = new BlockPistonRetractEvent(
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            MapFace(source.Direction),
            ReadBlockStates(source.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchLeavesDecay(BedrockEvent source)
    {
        var contract = new LeavesDecayEvent(
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.BlockType,
            ReadBlockStates(source.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchWeatherChange(BedrockEvent source)
    {
        var contract = new WeatherChangeEvent(source.World, source.State != 0);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchThunderChange(BedrockEvent source)
    {
        var contract = new ThunderChangeEvent(source.World, source.State != 0);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchEntityKnockback(BedrockEvent source)
    {
        var contract = new EntityKnockbackEvent(
            source.EntityType,
            source.EntityId,
            source.World,
            source.X,
            source.Y,
            source.Z,
            source.SourceEntityType,
            source.SourceEntityId,
            new Vector3(source.KnockbackX, source.KnockbackY, source.KnockbackZ)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private void DispatchEntityTeleport(BedrockEvent source)
    {
        var from = new PlayerLocation(
            source.World,
            source.FromX,
            source.FromY,
            source.FromZ,
            source.FromYaw,
            source.FromPitch
        );
        var to = new PlayerLocation(
            source.World,
            source.ToX,
            source.ToY,
            source.ToZ,
            source.ToYaw,
            source.ToPitch
        );
        var contract = new EntityTeleportEvent(source.EntityType, source.EntityId, from, to);
        _bus.Publish(contract);
        if (!ReferenceEquals(contract.To, to))
        {
            source.ToX = contract.To.X;
            source.ToY = contract.To.Y;
            source.ToZ = contract.To.Z;
            source.ToYaw = contract.To.Yaw;
            source.ToPitch = contract.To.Pitch;
        }

        if (contract.IsCancelled)
        {
            source.Cancelled = true;
        }
    }

    private ItemMetaSnapshot ReadItemMeta(BedrockEvent source)
    {
        var lore = Array.Empty<string>();
        if (source.ItemLore.Length != 0)
        {
            if (BedrockEventPayload.TryParseStringArray(source.ItemLore, out var parsed))
            {
                lore = parsed.Count == 0 ? Array.Empty<string>() : [.. parsed];
            }
            else
            {
                _log("An item lore payload could not be parsed; the event carries no lore.");
            }
        }

        var displayName = source.ItemDisplayName.Length == 0 ? null : source.ItemDisplayName;
        if (source.ItemData == 0 && displayName is null && lore.Length == 0)
        {
            return ItemMetaSnapshot.Empty;
        }

        return new ItemMetaSnapshot(source.ItemData, displayName, lore);
    }

    private BlockSnapshot? ReadPlaceSnapshot(
        int x,
        int y,
        int z,
        string blockType,
        string blockStates
    )
    {
        if (blockType.Length == 0)
        {
            return null;
        }

        return new BlockSnapshot(x, y, z, blockType, ReadBlockStates(blockStates));
    }

    private IReadOnlyDictionary<string, object>? ReadBlockStates(string blockStates)
    {
        if (BedrockEventPayload.TryParseBlockStates(blockStates, out var states))
        {
            return states;
        }

        _log("A block state payload could not be parsed; the event carries no block states.");
        return null;
    }

    private static BlockFace MapFace(int face) =>
        face is >= -1 and <= 5 ? (BlockFace)face : BlockFace.Unknown;
}
