using Hosihikari.Binding;
using Hosihikari.Binding.Endstone;
using Hosihikari.Carrier;
using Hosihikari.Carrier.Endstone;
using Hosihikari.Extension.Abstractions;
using Microsoft.Extensions.Logging;
using ContractBlockBreak = Hosihikari.Extension.Event.BlockBreakEvent;
using ContractBlockCook = Hosihikari.Extension.Event.BlockCookEvent;
using ContractBlockExplode = Hosihikari.Extension.Event.BlockExplodeEvent;
using ContractBlockFace = Hosihikari.Extension.Event.BlockFace;
using ContractBlockPistonExtend = Hosihikari.Extension.Event.BlockPistonExtendEvent;
using ContractBlockPistonRetract = Hosihikari.Extension.Event.BlockPistonRetractEvent;
using ContractBlockPlace = Hosihikari.Extension.Event.BlockPlaceEvent;
using ContractChunkLoad = Hosihikari.Extension.Event.ChunkLoadEvent;
using ContractChunkUnload = Hosihikari.Extension.Event.ChunkUnloadEvent;
using ContractLeavesDecay = Hosihikari.Extension.Event.LeavesDecayEvent;
using ContractBlockSnapshot = Hosihikari.Extension.Event.BlockSnapshot;
using ContractChat = Hosihikari.Extension.Event.PlayerChatEvent;
using ContractCommand = Hosihikari.Extension.Event.PlayerCommandEvent;
using ContractConsume = Hosihikari.Extension.Event.PlayerItemConsumeEvent;
using ContractCraftItem = Hosihikari.Extension.Event.CraftItemEvent;
using ContractDamage = Hosihikari.Extension.Event.EntityDamageEvent;
using ContractDeath = Hosihikari.Extension.Event.EntityDeathEvent;
using ContractDropItem = Hosihikari.Extension.Event.PlayerDropItemEvent;
using ContractEntityContainer = Hosihikari.Extension.Event.EntityContainerTransactionEvent;
using ContractEntityExplode = Hosihikari.Extension.Event.EntityExplodeEvent;
using ContractEntityKnockback = Hosihikari.Extension.Event.EntityKnockbackEvent;
using ContractEntityRemove = Hosihikari.Extension.Event.EntityRemoveEvent;
using ContractEntitySpawn = Hosihikari.Extension.Event.EntitySpawnEvent;
using ContractEntityTeleport = Hosihikari.Extension.Event.EntityTeleportEvent;
using ContractEquipmentSnapshot = Hosihikari.Extension.Event.EntityEquipmentSnapshot;
using ContractGameMode = Hosihikari.Extension.Event.GameMode;
using ContractGameModeChange = Hosihikari.Extension.Event.PlayerGameModeChangeEvent;
using ContractHand = Hosihikari.Extension.Event.PlayerHand;
using ContractHeld = Hosihikari.Extension.Event.PlayerItemHeldEvent;
using ContractInteract = Hosihikari.Extension.Event.PlayerInteractEvent;
using ContractInventoryClick = Hosihikari.Extension.Event.InventoryClickEvent;
using ContractInventoryClose = Hosihikari.Extension.Event.InventoryCloseEvent;
using ContractInventoryOpen = Hosihikari.Extension.Event.InventoryOpenEvent;
using ContractInteractAction = Hosihikari.Extension.Event.PlayerInteractAction;
using ContractInteractActor = Hosihikari.Extension.Event.PlayerInteractActorEvent;
using ContractInteractActorAction = Hosihikari.Extension.Event.PlayerInteractActorAction;
using ContractInteractActorAfter = Hosihikari.Extension.Event.PlayerInteractActorAfterEvent;
using ContractJoin = Hosihikari.Extension.Event.PlayerJoinEvent;
using ContractKick = Hosihikari.Extension.Event.PlayerKickEvent;
using ContractLeave = Hosihikari.Extension.Event.PlayerLeaveEvent;
using ContractLocation = Hosihikari.Extension.Event.PlayerLocation;
using ContractLogin = Hosihikari.Extension.Event.PlayerLoginEvent;
using ContractMapInitialize = Hosihikari.Extension.Event.MapInitializeEvent;
using ContractMove = Hosihikari.Extension.Event.PlayerMoveEvent;
using ContractPacketReceive = Hosihikari.Extension.Event.PacketReceiveEvent;
using ContractPacketSend = Hosihikari.Extension.Event.PacketSendEvent;
using ContractPickupItem = Hosihikari.Extension.Event.PlayerPickupItemEvent;
using ContractPluginDisable = Hosihikari.Extension.Event.PluginDisableEvent;
using ContractPluginEnable = Hosihikari.Extension.Event.PluginEnableEvent;
using ContractRespawn = Hosihikari.Extension.Event.PlayerRespawnEvent;
using ContractServerCommand = Hosihikari.Extension.Event.ServerCommandEvent;
using ContractServerListPing = Hosihikari.Extension.Event.ServerListPingEvent;
using ContractServerLoad = Hosihikari.Extension.Event.ServerLoadEvent;
using ContractServerLoadType = Hosihikari.Extension.Event.ServerLoadType;
using ContractSignEdit = Hosihikari.Extension.Event.PlayerSignEditEvent;
using ContractSignFace = Hosihikari.Extension.Event.SignFace;
using ContractTeleport = Hosihikari.Extension.Event.PlayerTeleportEvent;
using ContractThunderChange = Hosihikari.Extension.Event.ThunderChangeEvent;
using ContractWeatherChange = Hosihikari.Extension.Event.WeatherChangeEvent;
using InteropActor = Hosihikari.Binding.Endstone.Interop.endstone.Actor;
using InteropItemMeta = Hosihikari.Binding.Endstone.Interop.endstone.ItemMeta;
using InteropPlugin = Hosihikari.Binding.Endstone.Interop.endstone.Plugin;
using InteropPlayer = Hosihikari.Binding.Endstone.Interop.endstone.Player;
using NativeEvent = Hosihikari.Binding.Endstone.Event;
using NativeInteractAction = Hosihikari.Binding.Endstone.PlayerInteractAction;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>
/// Feeds the carrier's player, block, entity-interaction, death, item and container events into
/// the framework bus.
/// </summary>
/// <remarks>
/// The carrier package injects the host plugin handle; without it the component starts with no
/// listeners instead of failing the boot. There is no per-subscription unregister call: stopping
/// drops the managed delegates, and the carrier removes the native handlers when it disables the
/// plugin.
/// <para>
/// Endstone rejects listener registration until the host plugin is enabled, and only logs the
/// rejection — so the listeners are registered through a <see cref="PluginEnableGate"/> and the
/// capability is marked available only afterwards. Marking it earlier would tell plugins events
/// are coming when nothing is attached.
/// </para>
/// <para>
/// Container transactions arrive through the shim's container bridge rather than the loader event
/// bus: the bridge is attached after the listeners register and detached on stop. The shim raises
/// each transaction before execution through the transaction-level changing event so handlers can
/// cancel it or rewrite moved quantities, then reports successful per-stack changes afterwards. A
/// failed attach is logged and leaves the other events available.
/// </para>
/// <para>
/// <c>InventoryOpenEvent</c>, <c>InventoryCloseEvent</c>, <c>InventoryClickEvent</c> and
/// <c>CraftItemEvent</c> likewise arrive through the shim's inventory bridge, attached on the next
/// server tick after the listeners register (the player-gameplay handler exists once the server
/// level loads); when the loaded shim predates those exports the attach is logged and the other
/// events stay available. Drop and pickup contracts carry the item stack's data value, display
/// name, lore and (where the carrier reports it) slot.
/// </para>
/// <para>
/// On Endstone 0.11.16 the native <c>ActorDeathEvent</c> is driven by <c>ActorKilledEvent</c>,
/// which misses non-player kills; fatal <c>ActorDamageEvent</c> and dead-actor
/// <c>ActorRemoveEvent</c> are folded in as fallbacks, deduplicated per actor id. Death events
/// are observation-only: the carrier exposes neither cancellation nor drops/experience, and the
/// contract carries the attributed-then-direct killer entity plus the player death message.
/// </para>
/// <para>
/// <c>ActorDamageEvent</c> also feeds <c>EntityDamageEvent</c> for every damaged living entity
/// (a player when the carrier routes the actor as one); the writable damage and cancel write
/// back to the native event before the death fallback runs. <c>PlayerRespawnEvent</c> and
/// <c>PlayerGameModeChangeEvent</c> feed the matching observation/cancellable contracts; only
/// the game mode change is cancellable.
/// </para>
/// <para>
/// <c>ActorSpawnEvent</c>, <c>ActorRemoveEvent</c>, <c>ActorExplodeEvent</c> and
/// <c>BlockExplodeEvent</c> feed <c>EntitySpawnEvent</c>, <c>EntityRemoveEvent</c>,
/// <c>EntityExplodeEvent</c> and <c>BlockExplodeEvent</c>. Spawn and the two explosions are
/// cancellable and write the cancel back to the native event; removal is observation-only,
/// skips players and shares the <c>ActorRemoveEvent</c> listener with the death fallback.
/// Explosion block lists are not exposed in this batch.
/// </para>
/// <para>
/// <c>BlockCookEvent</c>, <c>BlockPistonExtendEvent</c>, <c>BlockPistonRetractEvent</c> and
/// <c>LeavesDecayEvent</c> feed their matching contracts with the block snapshot (world,
/// coordinates, type, states and JSON), the cook source/result item snapshots and the piston
/// direction; all four are cancellable and write the cancel back to the native event.
/// <c>BlockCookEvent</c> fires only for campfires. LeviLamina and Bedrock do not publish these
/// four contracts yet.
/// </para>
/// <para>
/// <c>ChunkLoadEvent</c> and <c>ChunkUnloadEvent</c> publish observation-only chunk events with
/// the dimension name and chunk coordinates; <c>WeatherChangeEvent</c> and
/// <c>ThunderChangeEvent</c> publish the target state and write cancellation back to the native
/// event; <c>ServerLoadEvent</c> maps startup/reload; and <c>ServerCommandEvent</c> publishes the
/// dedicated server console's command with writable command text and cancellation, alongside the
/// existing armor-stand snapshot taken for every server command.
/// </para>
/// <para>
/// <c>ServerListPingEvent</c> publishes the ping response fields and writes changed writable
/// fields (message of the day, player counts, level name, version string and game mode) back to
/// the native event; cancelling suppresses the response, and Endstone dispatches it asynchronously
/// so handlers may run on a network thread. <c>MapInitializeEvent</c> publishes the initialized
/// map view observation-only. <c>PluginEnableEvent</c> and <c>PluginDisableEvent</c> publish the
/// enabled or disabled plugin name observation-only; plugins enabled before the listener is
/// registered are not observed. <c>PacketReceiveEvent</c> and <c>PacketSendEvent</c> publish every
/// packet's player (when present), id and string payload; cancelling skips inbound handling or
/// drops the outbound packet, and the sign packet bridge runs only for a packet that was not
/// cancelled. LeviLamina and the self-hosted Bedrock carrier do not publish these six contracts
/// yet.
/// </para>
/// <para>
/// <c>ActorKnockbackEvent</c> feeds <c>EntityKnockbackEvent</c> (living mobs, with the source
/// actor and a read-only knockback vector snapshot) and <c>ActorTeleportEvent</c> feeds
/// <c>EntityTeleportEvent</c> (non-player actors, with writable from/to locations); cancelling
/// writes back to the native event, and replacement locations are written back in place.
/// </para>
/// <para>
/// <c>PlayerKickEvent</c>, <c>PlayerLoginEvent</c>, <c>PlayerMoveEvent</c>,
/// <c>PlayerTeleportEvent</c>, <c>PlayerItemHeldEvent</c> and <c>PlayerItemConsumeEvent</c> feed
/// their matching contracts; reasons, kick messages and move/teleport locations are writable
/// and cancel writes back to the native event.
/// </para>
/// <para>
/// <c>PlayerInteractActorEvent</c> carries the held main-hand item and the actor's pre-state
/// sheared/leashed flags; a non-cancelled interaction schedules an observation-only
/// <c>PlayerInteractActorAfterEvent</c> for the next tick, classifying the action from the
/// before and after flags. The same tick-delayed snapshot diff publishes
/// <c>EntityContainerTransactionEvent</c> for armor-stand equipment changes; item-frame
/// placement, rotation and break changes are observed around the block interact and break
/// events and published through the same contract. Death events carry the dead actor's unique
/// id, custom name and always-visible name-tag flag. Sign edits are published as
/// <c>PlayerSignEditEvent</c> from the shim's packet parsing bridge over
/// <c>PacketReceiveEvent</c> (BlockActorData) and <c>PacketSendEvent</c> (OpenSign, remembered
/// for the edit-face fallback).
/// </para>
/// </remarks>
public sealed class EventPublisherComponent : ICarrierComponent
{
    private const int RecentDeathCapacity = 256;
    private const int OpenSignPacketId = 303;
    private const int BlockActorDataPacketId = 56;
    private const string ArmorStandActorType = "minecraft:armor_stand";
    private const string ItemFrameContainerType = "minecraft:item_frame";
    private const string GlowItemFrameContainerType = "minecraft:glow_item_frame";

    private readonly List<EventSubscription> _subscriptions = [];
    private readonly HashSet<long> _reportedDeaths = [];
    private readonly Queue<long> _reportedDeathOrder = new();
    private readonly Dictionary<long, string> _lastDamageTypes = [];
    private readonly Dictionary<long, EndstoneItemStackSnapshot[]> _armorStandEquipment = [];
    private readonly Lock _pendingGate = new();
    private readonly Dictionary<ItemFrameKey, ItemFramePending> _itemFramePending = [];
    private readonly Dictionary<ArmorStandKey, EndstoneItemStackSnapshot[]> _armorStandPending = [];
    private IEventBus? _bus;
    private BindingScope? _scope;
    private Plugin? _plugin;
    private ILogger? _logger;
    private PluginEnableGate? _gate;
    private EndstoneContainerService? _containerService;
    private EndstoneEntityContainerService? _entityContainerService;
    private EndstoneInventoryService? _inventoryService;
    private ServerExecutor? _afterExecutor;
    private IEndstoneSignPacketBridge? _signPacketBridge;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_subscriptions.Count != 0 || _gate is not null)
        {
            throw new InvalidOperationException("The event publisher is already started.");
        }

        if (
            context.CarrierServices.GetService(typeof(ICarrierHost))
            is not ICarrierHost { Handle: not 0 } host
        )
        {
            return ValueTask.CompletedTask;
        }

        var scope = BindingScope.For(typeof(EventPublisherComponent).Assembly);
        _scope = scope;
        _plugin = Plugin.From(InteropPlugin.Borrow(host.Handle), scope);
        _bus = context.Events;
        _logger = context.Logger;
        _gate = PluginEnableGate.RunWhenEnabled(_plugin, Register, _logger);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _gate?.Dispose();
        _gate = null;

        _containerService?.Stop();
        _containerService = null;
        _inventoryService?.Stop();
        _inventoryService = null;
        _entityContainerService = null;
        _afterExecutor = null;
        _signPacketBridge = null;

        lock (_pendingGate)
        {
            _itemFramePending.Clear();
            _armorStandPending.Clear();
        }

        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        _reportedDeaths.Clear();
        _reportedDeathOrder.Clear();
        _lastDamageTypes.Clear();
        _armorStandEquipment.Clear();
        _bus = null;
        _scope = null;
        _plugin = null;
        _logger = null;
        return ValueTask.CompletedTask;
    }

    /// <summary>Registers the native listeners; runs on the server thread after enable.</summary>
    private void Register()
    {
        var plugin = _plugin;
        var bus = _bus;
        var scope = _scope;
        if (plugin is null || bus is null || scope is null)
        {
            return;
        }

        try
        {
            _subscriptions.Add(EventBus.Register(plugin, "PlayerJoinEvent", OnJoin, scope: scope));
            _subscriptions.Add(EventBus.Register(plugin, "PlayerQuitEvent", OnQuit, scope: scope));
            _subscriptions.Add(EventBus.Register(plugin, "PlayerChatEvent", OnChat, scope: scope));
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerCommandEvent", OnCommand, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ServerCommandEvent", OnServerCommand, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "BlockBreakEvent", OnBlockBreak, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "BlockPlaceEvent", OnBlockPlace, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerInteractEvent", OnPlayerInteract, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(
                    plugin,
                    "PlayerInteractActorEvent",
                    OnPlayerInteractActor,
                    scope: scope
                )
            );
            _subscriptions.Add(
                EventBus.Register(
                    plugin,
                    "PlayerRespawnEvent",
                    OnPlayerRespawn,
                    scope: scope
                )
            );
            _subscriptions.Add(
                EventBus.Register(
                    plugin,
                    "PlayerGameModeChangeEvent",
                    OnPlayerGameModeChange,
                    scope: scope
                )
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerKickEvent", OnPlayerKick, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerLoginEvent", OnPlayerLogin, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerMoveEvent", OnPlayerMove, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerTeleportEvent", OnPlayerTeleport, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerItemHeldEvent", OnPlayerItemHeld, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(
                    plugin,
                    "PlayerItemConsumeEvent",
                    OnPlayerItemConsume,
                    scope: scope
                )
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorSpawnEvent", OnActorSpawn, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorExplodeEvent", OnActorExplode, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "BlockExplodeEvent", OnBlockExplode, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "BlockCookEvent", OnBlockCook, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(
                    plugin,
                    "BlockPistonExtendEvent",
                    OnBlockPistonExtend,
                    scope: scope
                )
            );
            _subscriptions.Add(
                EventBus.Register(
                    plugin,
                    "BlockPistonRetractEvent",
                    OnBlockPistonRetract,
                    scope: scope
                )
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "LeavesDecayEvent", OnLeavesDecay, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorKnockbackEvent", OnActorKnockback, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorTeleportEvent", OnActorTeleport, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorDeathEvent", OnActorDeath, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorDamageEvent", OnActorDamage, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorRemoveEvent", OnActorRemove, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerDeathEvent", OnPlayerDeath, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerDropItemEvent", OnPlayerDropItem, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerPickupItemEvent", OnPlayerPickupItem, scope: scope)
            );
            StartSignPackets();
            _subscriptions.Add(
                EventBus.Register(plugin, "PacketSendEvent", OnPacketSend, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PacketReceiveEvent", OnPacketReceive, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ChunkLoadEvent", OnChunkLoad, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ChunkUnloadEvent", OnChunkUnload, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "WeatherChangeEvent", OnWeatherChange, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ThunderChangeEvent", OnThunderChange, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ServerLoadEvent", OnServerLoad, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ServerListPingEvent", OnServerListPing, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "MapInitializeEvent", OnMapInitialize, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PluginEnableEvent", OnPluginEnable, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PluginDisableEvent", OnPluginDisable, scope: scope)
            );
            StartContainer();
            StartEntityContainer();
            StartInventory();
            EventExtension.MarkAvailable();
        }
        catch (Exception exception)
        {
            _logger?.LogError(exception, "The event listeners could not be registered.");
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }
    }

    /// <summary>Attaches the container transaction bridge; failure leaves the other events on.</summary>
    private void StartContainer()
    {
        var bus = _bus;
        if (bus is null || _containerService is not null)
        {
            return;
        }

        try
        {
            var bridge = new EndstoneContainerBridge(EndstoneContainerBridge.DefaultPath, LogContainer);
            var service = new EndstoneContainerService(
                bridge,
                bus,
                ResolveContainerPlayer,
                ResolveContainerType,
                LogContainer
            );
            service.Start();
            _containerService = service;
        }
        catch (Exception exception)
        {
            _logger?.LogError(exception, "The container transaction bridge could not be attached.");
        }
    }

    private void LogContainer(string message) => _logger?.LogWarning("{Message}", message);

    /// <summary>Loads the entity-container read exports; failure leaves the other events on.</summary>
    private void StartEntityContainer()
    {
        var bus = _bus;
        if (bus is null || _entityContainerService is not null)
        {
            return;
        }

        try
        {
            var bridge = new EndstoneEntityContainerBridge(
                EndstoneEntityContainerBridge.DefaultPath
            );
            _entityContainerService = new EndstoneEntityContainerService(
                bridge,
                bus,
                LogEntityContainer
            );
        }
        catch (Exception exception)
        {
            _logger?.LogError(
                exception,
                "The entity container read bridge could not be loaded."
            );
        }
    }

    private void LogEntityContainer(string message) => _logger?.LogWarning("{Message}", message);

    /// <summary>
    /// Schedules the inventory bridge; the player-gameplay handler exists only once the server
    /// level loads, after the plugins enable.
    /// </summary>
    /// <remarks>A shim without the exports logs and leaves the other events available.</remarks>
    private void StartInventory()
    {
        var bus = _bus;
        var plugin = _plugin;
        if (bus is null || plugin is null || _inventoryService is not null)
        {
            return;
        }

        EndstoneInventoryService service;
        try
        {
            var bridge = new EndstoneInventoryBridge(
                EndstoneInventoryBridge.DefaultPath,
                LogInventory
            );
            service = new EndstoneInventoryService(
                bridge,
                bus,
                ResolveContainerPlayer,
                ResolveContainerType,
                LogInventory
            );
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The inventory event bridge could not be loaded.");
            return;
        }

        try
        {
            var executor = _afterExecutor ??= new ServerExecutor(plugin);
            executor.Post(() => StartInventoryNow(service));
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The inventory event bridge could not be scheduled.");
        }
    }

    private void StartInventoryNow(EndstoneInventoryService service)
    {
        if (_bus is null || _inventoryService is not null)
        {
            return;
        }

        try
        {
            service.Start();
            _inventoryService = service;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The inventory event bridge could not be attached.");
        }
    }

    private void LogInventory(string message) => _logger?.LogWarning("{Message}", message);

    /// <summary>Finds the live Endstone player behind a container callback's name/xuid.</summary>
    private IPlayerView ResolveContainerPlayer(string name, string xuid)
    {
        var scope = _scope;
        var plugin = _plugin;
        if (scope is not null && plugin is not null)
        {
            try
            {
                var server = plugin.Interop.getServer();
                if (server is not null)
                {
                    Player? nameMatch = null;
                    foreach (var handle in server.getOnlinePlayers())
                    {
                        if (handle == 0)
                        {
                            continue;
                        }

                        var player = Player.From(InteropPlayer.Borrow(handle), scope);
                        if (xuid.Length != 0 && string.Equals(player.Xuid, xuid, StringComparison.Ordinal))
                        {
                            return new EndstonePlayerView(player);
                        }

                        if (name.Length != 0 && string.Equals(player.Name, name, StringComparison.Ordinal))
                        {
                            nameMatch ??= player;
                        }
                    }

                    if (nameMatch is not null)
                    {
                        return new EndstonePlayerView(nameMatch);
                    }
                }
            }
            catch (Exception exception)
            {
                _logger?.LogDebug(
                    exception,
                    "The container transaction player could not be resolved."
                );
            }
        }

        return new EndstoneContainerPlayerView(name, xuid);
    }

    /// <summary>Resolves the container block type through Endstone's dimension block lookup.</summary>
    private string ResolveContainerType(string world, int x, int y, int z)
    {
        var plugin = _plugin;
        if (plugin is null || world.Length == 0)
        {
            return string.Empty;
        }

        try
        {
            var level = plugin.Interop.getServer()?.getLevel();
            var dimension = level?.getDimension(world);
            if (dimension is null)
            {
                return string.Empty;
            }

            using var block = dimension.getBlockAt(x, y, z);
            return block?.getType() ?? string.Empty;
        }
        catch (Exception exception)
        {
            _logger?.LogDebug(exception, "The container block type could not be resolved.");
            return string.Empty;
        }
    }

    private void OnJoin(NativeEvent native)
    {
        if (native.AsPlayerJoin() is not { Player: { } player })
        {
            return;
        }

        _bus?.Publish(new ContractJoin(new EndstonePlayerView(player)));
    }

    private void OnQuit(NativeEvent native)
    {
        if (native.AsPlayerQuit() is not { Player: { } player })
        {
            return;
        }

        _bus?.Publish(new ContractLeave(new EndstonePlayerView(player)));
    }

    private void OnChat(NativeEvent native)
    {
        if (native.AsPlayerChat() is not { Player: { } player } chat)
        {
            return;
        }

        var sentMessage = chat.Message;
        var sentFormat = chat.Format;
        var recipientPlayers = chat.Recipients;
        var recipients = new IPlayerView[recipientPlayers.Count];
        for (var index = 0; index < recipients.Length; index++)
        {
            recipients[index] = new EndstonePlayerView(recipientPlayers[index]);
        }

        var contract = new ContractChat(
            new EndstonePlayerView(player),
            sentMessage,
            sentFormat,
            recipients
        );
        _bus?.Publish(contract);
        if (contract.Format != sentFormat)
        {
            chat.Format = contract.Format;
        }

        if (contract.Message != sentMessage)
        {
            chat.Message = contract.Message;
        }

        if (contract.IsCancelled)
        {
            chat.Cancel();
        }
    }

    private void OnCommand(NativeEvent native)
    {
        SnapshotArmorStands();
        if (native.AsPlayerCommand() is not { Player: { } player } command)
        {
            return;
        }

        var contract = new ContractCommand(new EndstonePlayerView(player), command.Command);
        _bus?.Publish(contract);
        if (contract.Command != command.Command)
        {
            command.Command = contract.Command;
        }

        if (contract.IsCancelled)
        {
            command.Cancel();
        }
    }

    private void OnServerCommand(NativeEvent native)
    {
        SnapshotArmorStands();
        if (native.AsServerCommand() is not { } command)
        {
            return;
        }

        var sentCommand = command.Command;
        var contract = new ContractServerCommand(command.Sender?.Name ?? string.Empty, sentCommand);
        _bus?.Publish(contract);
        if (!string.Equals(contract.Command, sentCommand, StringComparison.Ordinal))
        {
            command.Command = contract.Command;
        }

        if (contract.IsCancelled)
        {
            command.Cancel();
        }
    }

    private void OnChunkLoad(NativeEvent native)
    {
        if (native.AsChunkLoad() is not { Chunk: { } chunk })
        {
            return;
        }

        _bus?.Publish(
            new ContractChunkLoad(chunk.Dimension?.getName() ?? string.Empty, chunk.X, chunk.Z)
        );
    }

    private void OnChunkUnload(NativeEvent native)
    {
        if (native.AsChunkUnload() is not { Chunk: { } chunk })
        {
            return;
        }

        _bus?.Publish(
            new ContractChunkUnload(chunk.Dimension?.getName() ?? string.Empty, chunk.X, chunk.Z)
        );
    }

    private void OnWeatherChange(NativeEvent native)
    {
        if (native.AsWeatherChange() is not { } weather)
        {
            return;
        }

        var contract = new ContractWeatherChange(
            ReadWeatherWorld(weather.Level),
            weather.ToWeatherState
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            weather.Cancel();
        }
    }

    private void OnThunderChange(NativeEvent native)
    {
        if (native.AsThunderChange() is not { } thunder)
        {
            return;
        }

        var contract = new ContractThunderChange(
            ReadWeatherWorld(thunder.Level),
            thunder.ToThunderState
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            thunder.Cancel();
        }
    }

    private void OnServerLoad(NativeEvent native)
    {
        if (native.AsServerLoad() is not { } load)
        {
            return;
        }

        _bus?.Publish(new ContractServerLoad(MapServerLoadType(load.Type)));
    }

    private void OnServerListPing(NativeEvent native)
    {
        if (native.AsServerListPing() is not { } ping)
        {
            return;
        }

        var motd = ping.Motd;
        var numPlayers = ping.NumPlayers;
        var maxPlayers = ping.MaxPlayers;
        var levelName = ping.LevelName;
        var version = ping.MinecraftVersionNetwork;
        var gameMode = ping.GameMode;
        var contract = new ContractServerListPing(
            motd,
            numPlayers,
            maxPlayers,
            levelName,
            version,
            MapGameMode(gameMode),
            ping.NetworkProtocolVersion,
            ping.ServerGuid,
            ping.LocalPort,
            ping.LocalPortV6
        );
        _bus?.Publish(contract);
        if (!string.Equals(contract.Motd, motd, StringComparison.Ordinal))
        {
            ping.Motd = contract.Motd;
        }

        if (contract.NumPlayers != numPlayers)
        {
            ping.NumPlayers = contract.NumPlayers;
        }

        if (contract.MaxPlayers != maxPlayers)
        {
            ping.MaxPlayers = contract.MaxPlayers;
        }

        if (!string.Equals(contract.LevelName, levelName, StringComparison.Ordinal))
        {
            ping.LevelName = contract.LevelName;
        }

        if (!string.Equals(contract.MinecraftVersionNetwork, version, StringComparison.Ordinal))
        {
            ping.MinecraftVersionNetwork = contract.MinecraftVersionNetwork;
        }

        var mappedGameMode = MapEndstoneGameMode(contract.GameMode);
        if (mappedGameMode != gameMode)
        {
            ping.GameMode = mappedGameMode;
        }

        if (contract.IsCancelled)
        {
            ping.Cancel();
        }
    }

    private void OnMapInitialize(NativeEvent native)
    {
        if (native.AsMapInitialize() is not { Map: { } map })
        {
            return;
        }

        _bus?.Publish(
            new ContractMapInitialize(
                map.Id,
                map.Dimension?.getName() ?? string.Empty,
                map.Scale,
                map.CenterX,
                map.CenterZ,
                map.IsLocked,
                map.IsUnlimitedTracking,
                map.IsVirtual
            )
        );
    }

    private void OnPluginEnable(NativeEvent native)
    {
        if (native.AsPluginEnable() is not { } enable)
        {
            return;
        }

        _bus?.Publish(new ContractPluginEnable(enable.Plugin?.Name ?? string.Empty));
    }

    private void OnPluginDisable(NativeEvent native)
    {
        if (native.AsPluginDisable() is not { } disable)
        {
            return;
        }

        _bus?.Publish(new ContractPluginDisable(disable.Plugin?.Name ?? string.Empty));
    }

    private static string ReadWeatherWorld(Level? level)
    {
        if (level is null)
        {
            return string.Empty;
        }

        return level.Interop.getDimension("Overworld")?.getName() ?? level.Name;
    }

    private void OnBlockBreak(NativeEvent native)
    {
        var breakEvent = native.AsBlockBreak();
        if (breakEvent is not { Player: { } player, Block: { } block })
        {
            return;
        }

        using var data = block.Data;
        var itemType = breakEvent.ItemType;
        var world = block.Dimension?.getName() ?? string.Empty;
        var blockType = block.Type;
        var states = data?.BlockStates;
        var contract = new ContractBlockBreak(
            new EndstonePlayerView(player),
            world,
            block.X,
            block.Y,
            block.Z,
            blockType,
            states,
            itemType.Length > 0,
            itemType
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            breakEvent.Cancel();
            return;
        }

        if (TryFrameContainerType(blockType, out var containerType))
        {
            CaptureItemFrameBreak(
                player,
                world,
                block.X,
                block.Y,
                block.Z,
                containerType,
                ReadFacingName(states)
            );
        }
    }

    private void OnBlockPlace(NativeEvent native)
    {
        var placeEvent = native.AsBlockPlace();
        if (placeEvent is not { Player: { } player, BlockPlacedState: { } placed })
        {
            return;
        }

        using var data = placed.Data;
        var itemType = placeEvent.ItemType;
        var replacedBlock = ReadBlockSnapshot(placeEvent.BlockReplaced);
        var againstBlock = ReadBlockSnapshot(placeEvent.BlockAgainst);
        var contract = new ContractBlockPlace(
            new EndstonePlayerView(player),
            placed.Dimension?.getName() ?? string.Empty,
            placed.X,
            placed.Y,
            placed.Z,
            placed.Type,
            data?.BlockStates,
            itemType.Length > 0,
            itemType,
            replacedBlock,
            againstBlock
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            placeEvent.Cancel();
        }
    }

    private void OnPlayerInteract(NativeEvent native)
    {
        var interact = native.AsPlayerInteract();
        if (interact is not { Player: { } player })
        {
            return;
        }

        var action = MapAction(interact.Action);
        var hasItem = interact.HasItem;
        var itemType = hasItem ? interact.ItemType : string.Empty;
        ContractInteract contract;
        var frameContainerType = string.Empty;
        string? frameFacing = null;
        var frameWorld = string.Empty;
        var frameX = 0;
        var frameY = 0;
        var frameZ = 0;
        if (interact.HasBlock && interact.Block is { } block)
        {
            using var data = block.Data;
            var states = data?.BlockStates;
            var world = block.Dimension?.getName() ?? string.Empty;
            contract = new ContractInteract(
                new EndstonePlayerView(player),
                action,
                world,
                block.X,
                block.Y,
                block.Z,
                block.Type,
                states,
                MapFace(interact.BlockFace),
                interact.ClickedPosition,
                hasItem,
                itemType
            );
            if (
                action is ContractInteractAction.RightClickBlock or ContractInteractAction.LeftClickBlock
                && TryFrameContainerType(block.Type, out var containerType)
            )
            {
                frameContainerType = containerType;
                frameFacing = ReadFacingName(states);
                frameWorld = world;
                frameX = block.X;
                frameY = block.Y;
                frameZ = block.Z;
            }
        }
        else
        {
            var world = player.Interop.AsActor()?.getDimension()?.getName() ?? string.Empty;
            contract = new ContractInteract(
                new EndstonePlayerView(player),
                action,
                world,
                hasItem,
                itemType
            );
        }

        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            interact.Cancel();
            return;
        }

        if (frameContainerType.Length != 0)
        {
            CaptureItemFrameInteraction(
                player,
                frameWorld,
                frameX,
                frameY,
                frameZ,
                frameContainerType,
                frameFacing
            );
        }
    }

    private void OnPlayerInteractActor(NativeEvent native)
    {
        var interact = native.AsPlayerInteractActor();
        if (interact is not { Player: { } player, Actor: { } actor })
        {
            return;
        }

        var actorType = actor.Type;
        var actorId = actor.Id;
        var actorRuntimeId = actor.RuntimeId;
        var (world, x, y, z) = ReadPosition(actor);
        var itemType = interact.ItemType;
        var hasItem = itemType.Length > 0;
        var beforeSheared = false;
        var beforeLeashed = false;
        try
        {
            beforeSheared = actor.IsSheared;
            beforeLeashed = actor.IsLeashed;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The actor interaction state could not be read.");
        }

        var contract = new ContractInteractActor(
            new EndstonePlayerView(player),
            actorType,
            actorId,
            actorRuntimeId,
            world,
            x,
            y,
            z,
            hasItem,
            itemType,
            beforeSheared,
            beforeLeashed
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            interact.Cancel();
            return;
        }

        ArmorStandKey? armorStandKey = null;
        EndstoneItemStackSnapshot[]? armorStandBefore = null;
        var service = _entityContainerService;
        if (service is not null && actorType == ArmorStandActorType)
        {
            try
            {
                var key = new ArmorStandKey(player.Handle, actorId);
                if (service.TryReadArmorStand(actor.Handle, out var slots))
                {
                    RememberArmorStandSlots(actorId, slots);
                    if (TryAddPending(_armorStandPending, key, slots))
                    {
                        armorStandKey = key;
                        armorStandBefore = slots;
                    }
                }
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(
                    exception,
                    "The armor stand equipment could not be observed."
                );
            }
        }

        ScheduleInteractActorAfter(
            player,
            actor,
            actorType,
            actorId,
            actorRuntimeId,
            world,
            x,
            y,
            z,
            hasItem,
            itemType,
            beforeSheared,
            beforeLeashed,
            armorStandKey,
            armorStandBefore
        );
    }

    private void ScheduleInteractActorAfter(
        Player player,
        Actor actor,
        string actorType,
        long actorId,
        ulong actorRuntimeId,
        string world,
        int x,
        int y,
        int z,
        bool hasItem,
        string itemType,
        bool beforeSheared,
        bool beforeLeashed,
        ArmorStandKey? armorStandKey = null,
        EndstoneItemStackSnapshot[]? armorStandBefore = null
    )
    {
        var bus = _bus;
        var plugin = _plugin;
        if (bus is null || plugin is null)
        {
            ReleaseArmorStandPending(armorStandKey);
            return;
        }

        ServerExecutor executor;
        try
        {
            executor = _afterExecutor ??= new ServerExecutor(plugin);
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The after-interaction task could not be scheduled.");
            ReleaseArmorStandPending(armorStandKey);
            return;
        }

        void PublishAfter()
        {
            ReleaseArmorStandPending(armorStandKey);
            try
            {
                bool afterSheared;
                bool afterLeashed;
                try
                {
                    afterSheared = actor.IsSheared;
                    afterLeashed = actor.IsLeashed;
                }
                catch (Exception exception)
                {
                    _logger?.LogWarning(
                        exception,
                        "The actor state after an interaction could not be read."
                    );
                    return;
                }

                var action = MapInteractActorAction(
                    beforeSheared,
                    beforeLeashed,
                    afterSheared,
                    afterLeashed
                );
                bus.Publish(
                    new ContractInteractActorAfter(
                        new EndstonePlayerView(player),
                        actorType,
                        actorId,
                        actorRuntimeId,
                        world,
                        x,
                        y,
                        z,
                        action,
                        hasItem,
                        itemType,
                        afterSheared,
                        afterLeashed
                    )
                );
                PublishArmorStandAfter(
                    player,
                    actor,
                    armorStandKey,
                    armorStandBefore,
                    actorType,
                    actorId,
                    actorRuntimeId,
                    world,
                    x,
                    y,
                    z
                );
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(exception, "The after-interaction callback threw.");
            }
        }

        try
        {
            // Endstone runs scheduler tasks in mainThreadHeartbeat before Level::tick, and a task
            // posted while that heartbeat drains runs on the next heartbeat. Posting twice puts
            // the state read after the tick that applies the interaction's sheared/leashed flags.
            executor.Post(() =>
            {
                try
                {
                    executor.Post(PublishAfter);
                }
                catch (Exception exception)
                {
                    _logger?.LogWarning(
                        exception,
                        "The after-interaction task could not be scheduled."
                    );
                    ReleaseArmorStandPending(armorStandKey);
                }
            });
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The after-interaction task could not be scheduled.");
            ReleaseArmorStandPending(armorStandKey);
        }
    }

    private void PublishArmorStandAfter(
        Player player,
        Actor actor,
        ArmorStandKey? key,
        EndstoneItemStackSnapshot[]? before,
        string actorType,
        long actorId,
        ulong actorRuntimeId,
        string world,
        int x,
        int y,
        int z
    )
    {
        if (key is null || before is null)
        {
            return;
        }

        var service = _entityContainerService;
        if (service is null)
        {
            return;
        }

        try
        {
            if (!service.TryReadArmorStand(actor.Handle, out var after))
            {
                return;
            }

            RememberArmorStandSlots(actorId, after);
            service.PublishArmorStandChanges(
                new EndstonePlayerView(player),
                world,
                x,
                y,
                z,
                actorType,
                actorId,
                actorRuntimeId,
                ArmorStandActorType,
                before,
                after
            );
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                exception,
                "The armor stand equipment change could not be published."
            );
        }
    }

    private void CaptureItemFrameInteraction(
        Player player,
        string world,
        int x,
        int y,
        int z,
        string containerType,
        string? facing
    )
    {
        var service = _entityContainerService;
        if (service is null)
        {
            return;
        }

        try
        {
            if (!service.TryReadItemFrame(world, x, y, z, out var before))
            {
                return;
            }

            var key = new ItemFrameKey(player.Handle, x, y, z);
            var pending = new ItemFramePending(
                player,
                world,
                x,
                y,
                z,
                containerType,
                facing,
                before
            );
            if (!TryAddPending(_itemFramePending, key, pending))
            {
                return;
            }

            ScheduleAfterTick(
                () => PublishItemFrameAfter(key),
                () => RemovePending(_itemFramePending, key),
                "item frame interaction"
            );
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The item frame interaction could not be observed.");
        }
    }

    private void CaptureItemFrameBreak(
        Player player,
        string world,
        int x,
        int y,
        int z,
        string containerType,
        string? facing
    )
    {
        var service = _entityContainerService;
        if (service is null)
        {
            return;
        }

        try
        {
            if (!service.TryReadItemFrame(world, x, y, z, out var before) || !before.HasItem)
            {
                return;
            }

            var key = new ItemFrameKey(player.Handle, x, y, z);
            var pending = new ItemFramePending(
                player,
                world,
                x,
                y,
                z,
                containerType,
                facing,
                before
            );
            if (!TryAddPending(_itemFramePending, key, pending))
            {
                return;
            }

            ScheduleAfterTick(
                () => PublishItemFrameAfter(key),
                () => RemovePending(_itemFramePending, key),
                "item frame break"
            );
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The item frame break could not be observed.");
        }
    }

    private void PublishItemFrameAfter(ItemFrameKey key)
    {
        ItemFramePending? pending;
        lock (_pendingGate)
        {
            _itemFramePending.Remove(key, out pending);
        }

        if (pending is null)
        {
            return;
        }

        var service = _entityContainerService;
        if (service is null)
        {
            return;
        }

        try
        {
            if (
                !service.TryReadItemFrame(
                    pending.World,
                    pending.X,
                    pending.Y,
                    pending.Z,
                    out var after
                )
            )
            {
                return;
            }

            service.PublishItemFrameChange(
                new EndstonePlayerView(pending.Player),
                pending.World,
                pending.X,
                pending.Y,
                pending.Z,
                pending.ContainerType,
                pending.Facing,
                pending.Before,
                after
            );
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The item frame change callback threw.");
        }
    }

    private void ScheduleAfterTick(Action callback, Action onScheduleFailed, string task)
    {
        var plugin = _plugin;
        if (plugin is null)
        {
            onScheduleFailed();
            return;
        }

        ServerExecutor executor;
        try
        {
            executor = _afterExecutor ??= new ServerExecutor(plugin);
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The {Task} task could not be scheduled.", task);
            onScheduleFailed();
            return;
        }

        try
        {
            executor.Post(() =>
            {
                try
                {
                    executor.Post(callback);
                }
                catch (Exception exception)
                {
                    _logger?.LogWarning(
                        exception,
                        "The {Task} task could not be scheduled.",
                        task
                    );
                    onScheduleFailed();
                }
            });
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The {Task} task could not be scheduled.", task);
            onScheduleFailed();
        }
    }

    private bool TryAddPending<TKey, TValue>(
        Dictionary<TKey, TValue> pending,
        TKey key,
        TValue value
    )
        where TKey : notnull
    {
        lock (_pendingGate)
        {
            return pending.TryAdd(key, value);
        }
    }

    private void RemovePending<TKey, TValue>(Dictionary<TKey, TValue> pending, TKey key)
        where TKey : notnull
    {
        lock (_pendingGate)
        {
            pending.Remove(key);
        }
    }

    private void ReleaseArmorStandPending(ArmorStandKey? key)
    {
        if (key is { } pendingKey)
        {
            RemovePending(_armorStandPending, pendingKey);
        }
    }

    private static bool TryFrameContainerType(string blockType, out string containerType)
    {
        switch (blockType)
        {
            case "minecraft:frame":
            case "minecraft:item_frame":
                containerType = ItemFrameContainerType;
                return true;
            case "minecraft:glow_frame":
            case "minecraft:glow_item_frame":
                containerType = GlowItemFrameContainerType;
                return true;
            default:
                containerType = string.Empty;
                return false;
        }
    }

    private static string? ReadFacingName(IReadOnlyDictionary<string, object>? states)
    {
        if (states is null || !states.TryGetValue("facing_direction", out var value))
        {
            return null;
        }

        var direction = value switch
        {
            int integer => integer,
            _ => -1,
        };
        return direction switch
        {
            0 => "DOWN",
            1 => "UP",
            2 => "NORTH",
            3 => "SOUTH",
            4 => "WEST",
            5 => "EAST",
            _ => null,
        };
    }

    internal static ContractInteractActorAction MapInteractActorAction(
        bool beforeSheared,
        bool beforeLeashed,
        bool afterSheared,
        bool afterLeashed
    )
    {
        if (!beforeSheared && afterSheared)
        {
            return ContractInteractActorAction.Shear;
        }

        if (!beforeLeashed && afterLeashed)
        {
            return ContractInteractActorAction.Leash;
        }

        if (beforeLeashed && !afterLeashed)
        {
            return ContractInteractActorAction.Unleash;
        }

        return ContractInteractActorAction.Generic;
    }

    private void StartSignPackets()
    {
        if (_signPacketBridge is not null)
        {
            return;
        }

        try
        {
            _signPacketBridge = new EndstoneSignPacketBridge(EndstoneSignPacketBridge.DefaultPath);
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The sign packet bridge could not be loaded.");
        }
    }

    private void OnPacketSend(NativeEvent native)
    {
        if (native.AsPacketSend() is not { } packet)
        {
            return;
        }

        var player = packet.Player;
        var contract = new ContractPacketSend(
            player is { } recipient ? new EndstonePlayerView(recipient) : null,
            packet.PacketId,
            packet.Payload
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            packet.Cancel();
            return;
        }

        var bridge = _signPacketBridge;
        if (bridge is null || packet.PacketId != OpenSignPacketId)
        {
            return;
        }

        try
        {
            var status = bridge.Open(native.Handle);
            if (status != EndstoneSignPacketStatus.Ok && status != EndstoneSignPacketStatus.Ignored)
            {
                _logger?.LogWarning(
                    "The sign open packet failed with status {Status}: {Detail}",
                    status,
                    bridge.LastError()
                );
            }
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The sign open packet handler threw.");
        }
    }

    private void OnPacketReceive(NativeEvent native)
    {
        if (native.AsPacketReceive() is not { } packet)
        {
            return;
        }

        var player = packet.Player;
        var contract = new ContractPacketReceive(
            player is { } sender ? new EndstonePlayerView(sender) : null,
            packet.PacketId,
            packet.Payload
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            packet.Cancel();
            return;
        }

        var bridge = _signPacketBridge;
        var bus = _bus;
        if (
            bridge is null
            || bus is null
            || player is null
            || packet.PacketId != BlockActorDataPacketId
        )
        {
            return;
        }

        try
        {
            var status = bridge.ReadEdit(native.Handle, out var record);
            if (status == EndstoneSignPacketStatus.Ignored)
            {
                return;
            }

            if (status != EndstoneSignPacketStatus.Ok || record is null)
            {
                _logger?.LogWarning(
                    "The sign edit packet failed with status {Status}: {Detail}",
                    status,
                    bridge.LastError()
                );
                return;
            }

            var world = ReadPosition(player.AsActor()).World;
            bus.Publish(
                new ContractSignEdit(
                    new EndstonePlayerView(player),
                    world,
                    record.X,
                    record.Y,
                    record.Z,
                    record.IsFront ? ContractSignFace.Front : ContractSignFace.Back,
                    record.Lines
                )
            );
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The sign edit packet handler threw.");
        }
    }

    private void OnPlayerRespawn(NativeEvent native)
    {
        if (native.AsPlayerRespawn() is not { Player: { } player })
        {
            return;
        }

        _bus?.Publish(new ContractRespawn(new EndstonePlayerView(player)));
    }

    private void OnPlayerGameModeChange(NativeEvent native)
    {
        if (native.AsPlayerGameModeChange() is not { Player: { } player } change)
        {
            return;
        }

        var contract = new ContractGameModeChange(
            new EndstonePlayerView(player),
            MapGameMode(change.NewGameMode)
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            change.Cancel();
        }
    }

    private void OnPlayerKick(NativeEvent native)
    {
        if (native.AsPlayerKick() is not { Player: { } player } kick)
        {
            return;
        }

        var reason = kick.Reason;
        var contract = new ContractKick(new EndstonePlayerView(player), reason);
        _bus?.Publish(contract);
        if (!string.Equals(contract.Reason, reason, StringComparison.Ordinal))
        {
            kick.Reason = contract.Reason;
        }

        if (contract.IsCancelled)
        {
            kick.Cancel();
        }
    }

    private void OnPlayerLogin(NativeEvent native)
    {
        if (native.AsPlayerLogin() is not { Player: { } player } login)
        {
            return;
        }

        var message = login.KickMessage;
        var contract = new ContractLogin(new EndstonePlayerView(player), message);
        _bus?.Publish(contract);
        if (!string.Equals(contract.KickMessage, message, StringComparison.Ordinal))
        {
            login.KickMessage = contract.KickMessage;
        }

        if (contract.IsCancelled)
        {
            login.Cancel();
        }
    }

    private void OnPlayerMove(NativeEvent native)
    {
        if (native.AsPlayerMove() is not { Player: { } player } move)
        {
            return;
        }

        var fromLocation = MapLocation(move.FromLocation);
        var toLocation = MapLocation(move.ToLocation);
        var contract = new ContractMove(new EndstonePlayerView(player), fromLocation, toLocation);
        _bus?.Publish(contract);
        if (!ReferenceEquals(contract.From, fromLocation))
        {
            move.FromLocation = ToIdiomaticLocation(contract.From);
        }

        if (!ReferenceEquals(contract.To, toLocation))
        {
            move.ToLocation = ToIdiomaticLocation(contract.To);
        }

        if (contract.IsCancelled)
        {
            move.Cancel();
        }
    }

    private void OnPlayerTeleport(NativeEvent native)
    {
        if (native.AsPlayerTeleport() is not { Player: { } player } teleport)
        {
            return;
        }

        var fromLocation = MapLocation(teleport.FromLocation);
        var toLocation = MapLocation(teleport.ToLocation);
        var contract = new ContractTeleport(
            new EndstonePlayerView(player),
            fromLocation,
            toLocation
        );
        _bus?.Publish(contract);
        if (!ReferenceEquals(contract.From, fromLocation))
        {
            teleport.FromLocation = ToIdiomaticLocation(contract.From);
        }

        var rotationChanged =
            contract.To.Yaw != toLocation.Yaw || contract.To.Pitch != toLocation.Pitch;
        if (!ReferenceEquals(contract.To, toLocation))
        {
            teleport.ToLocation = ToIdiomaticLocation(contract.To);
        }

        if (contract.IsCancelled)
        {
            teleport.Cancel();
            return;
        }

        // Endstone's teleport hook passes only the destination coordinates to the native
        // teleport and ignores the event's rotation, so apply a rewritten destination rotation
        // to the player before the teleport proceeds.
        if (rotationChanged)
        {
            player.AsActor()?.Interop.setRotation(contract.To.Yaw, contract.To.Pitch);
        }
    }

    private void OnPlayerItemHeld(NativeEvent native)
    {
        if (native.AsPlayerItemHeld() is not { Player: { } player } held)
        {
            return;
        }

        var contract = new ContractHeld(
            new EndstonePlayerView(player),
            held.PreviousSlot,
            held.NewSlot
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            held.Cancel();
        }
    }

    private void OnPlayerItemConsume(NativeEvent native)
    {
        if (native.AsPlayerItemConsume() is not { Player: { } player } consume)
        {
            return;
        }

        var item = consume.Item;
        var itemType = item?.TypeId ?? string.Empty;
        var amount = item?.Amount ?? 0;
        item?.Dispose();
        var contract = new ContractConsume(
            new EndstonePlayerView(player),
            itemType,
            amount,
            MapHand(consume.Hand)
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            consume.Cancel();
        }
    }

    private void OnActorDeath(NativeEvent native)
    {
        if (native.AsActorDeath() is not { Actor: { } actor } death)
        {
            return;
        }

        var source = death.DamageSource;
        PublishMobDeath(actor, source, source?.Type ?? string.Empty);
    }

    private void OnActorDamage(NativeEvent native)
    {
        if (native.AsActorDamage() is not { Actor: { } mob } damage)
        {
            return;
        }

        var actor = mob.AsActor();
        if (actor is null)
        {
            return;
        }

        var source = damage.DamageSource;
        if (actor.Type == ArmorStandActorType)
        {
            RememberArmorStandEquipment(actor);
        }

        PublishDamage(actor, damage, source);
        if (damage.IsCancelled || IsPlayer(actor))
        {
            return;
        }

        var damageType = source?.Type ?? string.Empty;
        var id = actor.Id;
        if (_lastDamageTypes.Count >= 1024)
        {
            _lastDamageTypes.Clear();
        }

        _lastDamageTypes[id] = damageType;
        if (mob.Health > 0)
        {
            return;
        }

        // Endstone 0.11.16 raises ActorDeathEvent from ActorKilledEvent, which misses deaths
        // that are not player kills; fatal ActorDamageEvent carries the same actor and source.
        PublishMobDeath(actor, source, damageType);
    }

    private void PublishDamage(Actor actor, ActorDamageEvent damage, DamageSource? source)
    {
        var player = IsPlayer(actor) ? actor.AsPlayer(_scope) : null;
        var attribution = ReadDeathAttribution(source);
        var (world, x, y, z) = ReadPosition(actor);
        var damageValue = damage.Damage;
        var contract = new ContractDamage(
            actor.Type,
            player is null ? null : new EndstonePlayerView(player),
            attribution.Killer,
            source?.Type ?? string.Empty,
            damageValue,
            world,
            x,
            y,
            z,
            attribution.KillerEntityType,
            attribution.KillerEntityId
        );
        _bus?.Publish(contract);
        if (contract.Damage != damageValue)
        {
            damage.Damage = contract.Damage;
        }

        if (contract.IsCancelled)
        {
            damage.Cancel();
        }
    }

    internal static ContractGameMode MapGameMode(Hosihikari.Binding.Endstone.GameMode mode) =>
        mode switch
        {
            Hosihikari.Binding.Endstone.GameMode.Survival => ContractGameMode.Survival,
            Hosihikari.Binding.Endstone.GameMode.Creative => ContractGameMode.Creative,
            Hosihikari.Binding.Endstone.GameMode.Adventure => ContractGameMode.Adventure,
            Hosihikari.Binding.Endstone.GameMode.Spectator => ContractGameMode.Spectator,
            _ => throw new ArgumentOutOfRangeException(
                nameof(mode),
                mode,
                "Unknown game mode."
            ),
        };

    internal static Hosihikari.Binding.Endstone.GameMode MapEndstoneGameMode(ContractGameMode mode) =>
        mode switch
        {
            ContractGameMode.Survival => Hosihikari.Binding.Endstone.GameMode.Survival,
            ContractGameMode.Creative => Hosihikari.Binding.Endstone.GameMode.Creative,
            ContractGameMode.Adventure => Hosihikari.Binding.Endstone.GameMode.Adventure,
            ContractGameMode.Spectator => Hosihikari.Binding.Endstone.GameMode.Spectator,
            _ => throw new ArgumentOutOfRangeException(
                nameof(mode),
                mode,
                "Unknown game mode."
            ),
        };

    internal static ContractServerLoadType MapServerLoadType(
        Hosihikari.Binding.Endstone.ServerLoadType type
    ) =>
        type switch
        {
            Hosihikari.Binding.Endstone.ServerLoadType.Startup => ContractServerLoadType.Startup,
            Hosihikari.Binding.Endstone.ServerLoadType.Reload => ContractServerLoadType.Reload,
            _ => throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "Unknown server load type."
            ),
        };

    internal static ContractHand MapHand(Hosihikari.Binding.Endstone.PlayerHand hand) =>
        hand switch
        {
            Hosihikari.Binding.Endstone.PlayerHand.MainHand => ContractHand.MainHand,
            Hosihikari.Binding.Endstone.PlayerHand.OffHand => ContractHand.OffHand,
            _ => throw new ArgumentOutOfRangeException(nameof(hand), hand, "Unknown player hand."),
        };

    internal static ContractLocation MapLocation(Hosihikari.Binding.Endstone.PlayerLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return new ContractLocation(
            location.World,
            location.X,
            location.Y,
            location.Z,
            location.Yaw,
            location.Pitch
        );
    }

    private static Hosihikari.Binding.Endstone.PlayerLocation ToIdiomaticLocation(
        ContractLocation location
    ) => new(location.World, location.X, location.Y, location.Z, location.Yaw, location.Pitch);

    private void OnActorSpawn(NativeEvent native)
    {
        if (native.AsActorSpawn() is not { Actor: { } actor } spawn)
        {
            return;
        }

        var (world, x, y, z) = ReadPosition(actor);
        var contract = new ContractEntitySpawn(actor.Type, actor.Id, world, x, y, z);
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            spawn.Cancel();
        }
    }

    private void OnActorExplode(NativeEvent native)
    {
        if (native.AsActorExplode() is not { } explode)
        {
            return;
        }

        var actor = explode.Actor;
        var location = explode.Location;
        string world;
        int x;
        int y;
        int z;
        if (location is not null)
        {
            world = location.World;
            x = (int)MathF.Floor(location.X);
            y = (int)MathF.Floor(location.Y);
            z = (int)MathF.Floor(location.Z);
        }
        else
        {
            (world, x, y, z) = ReadPosition(actor);
        }

        var contract = new ContractEntityExplode(
            actor?.Type ?? string.Empty,
            actor?.Id ?? 0,
            world,
            x,
            y,
            z
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            explode.Cancel();
        }
    }

    private void OnBlockExplode(NativeEvent native)
    {
        if (native.AsBlockExplode() is not { Block: { } block } explode)
        {
            return;
        }

        using var data = block.Data;
        var contract = new ContractBlockExplode(
            block.Dimension?.getName() ?? string.Empty,
            block.X,
            block.Y,
            block.Z,
            block.Type,
            data?.BlockStates
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            explode.Cancel();
        }
    }

    private void OnBlockCook(NativeEvent native)
    {
        if (native.AsBlockCook() is not { Block: { } block } cook)
        {
            return;
        }

        using var data = block.Data;
        var source = cook.Source;
        var result = cook.Result;
        var sourceItemType = source?.TypeId ?? string.Empty;
        var sourceAmount = source?.Amount ?? 0;
        source?.Dispose();
        var resultItemType = result?.TypeId ?? string.Empty;
        var resultAmount = result?.Amount ?? 0;
        result?.Dispose();
        var contract = new ContractBlockCook(
            block.Dimension?.getName() ?? string.Empty,
            block.X,
            block.Y,
            block.Z,
            block.Type,
            data?.BlockStates,
            sourceItemType,
            sourceAmount,
            resultItemType,
            resultAmount
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            cook.Cancel();
        }
    }

    private void OnBlockPistonExtend(NativeEvent native)
    {
        if (native.AsBlockPistonExtend() is not { Block: { } block } piston)
        {
            return;
        }

        using var data = block.Data;
        var contract = new ContractBlockPistonExtend(
            block.Dimension?.getName() ?? string.Empty,
            block.X,
            block.Y,
            block.Z,
            block.Type,
            MapFace(piston.Direction),
            data?.BlockStates
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            piston.Cancel();
        }
    }

    private void OnBlockPistonRetract(NativeEvent native)
    {
        if (native.AsBlockPistonRetract() is not { Block: { } block } piston)
        {
            return;
        }

        using var data = block.Data;
        var contract = new ContractBlockPistonRetract(
            block.Dimension?.getName() ?? string.Empty,
            block.X,
            block.Y,
            block.Z,
            block.Type,
            MapFace(piston.Direction),
            data?.BlockStates
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            piston.Cancel();
        }
    }

    private void OnLeavesDecay(NativeEvent native)
    {
        if (native.AsLeavesDecay() is not { Block: { } block } decay)
        {
            return;
        }

        using var data = block.Data;
        var contract = new ContractLeavesDecay(
            block.Dimension?.getName() ?? string.Empty,
            block.X,
            block.Y,
            block.Z,
            block.Type,
            data?.BlockStates
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            decay.Cancel();
        }
    }

    private void OnActorKnockback(NativeEvent native)
    {
        if (native.AsActorKnockback() is not { } knockback)
        {
            return;
        }

        var actor = knockback.Actor?.AsActor();
        var source = knockback.Source;
        var (world, x, y, z) = ReadPosition(actor);
        var contract = new ContractEntityKnockback(
            actor?.Type ?? string.Empty,
            actor?.Id ?? 0,
            world,
            x,
            y,
            z,
            source?.Type ?? string.Empty,
            source?.Id ?? 0,
            knockback.Knockback
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            knockback.Cancel();
        }
    }

    private void OnActorTeleport(NativeEvent native)
    {
        if (native.AsActorTeleport() is not { } teleport)
        {
            return;
        }

        var actor = teleport.Actor;
        var fromLocation = MapLocation(teleport.FromLocation);
        var toLocation = MapLocation(teleport.ToLocation);
        var contract = new ContractEntityTeleport(
            actor?.Type ?? string.Empty,
            actor?.Id ?? 0,
            fromLocation,
            toLocation
        );
        _bus?.Publish(contract);
        if (!ReferenceEquals(contract.From, fromLocation))
        {
            teleport.FromLocation = ToIdiomaticLocation(contract.From);
        }

        if (!ReferenceEquals(contract.To, toLocation))
        {
            teleport.ToLocation = ToIdiomaticLocation(contract.To);
        }

        if (contract.IsCancelled)
        {
            teleport.Cancel();
        }
    }

    private void OnActorRemove(NativeEvent native)
    {
        if (native.AsActorRemove() is not { Actor: { } actor })
        {
            return;
        }

        var id = actor.Id;
        _lastDamageTypes.Remove(id, out var damageType);
        if (IsPlayer(actor))
        {
            return;
        }

        var (world, x, y, z) = ReadPosition(actor);
        _bus?.Publish(new ContractEntityRemove(actor.Type, id, world, x, y, z));

        // Armor stands extend Mob in Bedrock, yet removal (including /kill) can happen with a
        // non-zero health, so they publish regardless of mob health and even when AsMob() is null.
        var isArmorStand = actor.Type == ArmorStandActorType;
        var mob = actor.AsMob();
        if (mob is null)
        {
            if (!isArmorStand)
            {
                return;
            }
        }
        else if (mob.Health > 0 && !isArmorStand)
        {
            return;
        }

        PublishMobDeath(actor, null, damageType ?? string.Empty);
        if (isArmorStand)
        {
            _armorStandEquipment.Remove(id);
        }
    }

    private void PublishMobDeath(Actor actor, DamageSource? source, string damageType)
    {
        var id = actor.Id;
        if (!_reportedDeaths.Add(id))
        {
            return;
        }

        _reportedDeathOrder.Enqueue(id);
        while (_reportedDeathOrder.Count > RecentDeathCapacity)
        {
            _reportedDeaths.Remove(_reportedDeathOrder.Dequeue());
        }

        var attribution = ReadDeathAttribution(source);
        var (world, x, y, z) = ReadPosition(actor);
        var metadata = ReadDeathMetadata(actor);
        var equipment = ReadDeathEquipment(actor);
        _bus?.Publish(
            new ContractDeath(
                actor.Type,
                null,
                attribution.Killer,
                damageType,
                world,
                x,
                y,
                z,
                attribution.KillerEntityType,
                attribution.KillerEntityId,
                entityId: metadata.EntityId,
                customName: metadata.CustomName,
                customNameVisible: metadata.CustomNameVisible,
                equipment: equipment
            )
        );
    }

    private IReadOnlyList<ContractEquipmentSnapshot> ReadDeathEquipment(Actor? actor)
    {
        if (actor is null || actor.Type != ArmorStandActorType)
        {
            return Array.Empty<ContractEquipmentSnapshot>();
        }

        var service = _entityContainerService;
        if (service is null)
        {
            return Array.Empty<ContractEquipmentSnapshot>();
        }

        try
        {
            var cached = _armorStandEquipment.TryGetValue(actor.Id, out var remembered)
                ? remembered
                : null;
            if (service.TryReadArmorStand(actor.Handle, out var slots))
            {
                var live = EndstoneEntityContainerService.BuildEquipmentSnapshot(slots);
                if (live.Count > 0)
                {
                    RememberArmorStandSlots(actor.Id, slots);
                    return live;
                }

                // Bedrock clears armor-stand equipment before ActorRemovedEvent reaches Endstone,
                // so fall back to the last snapshot taken before removal.
                return cached is null
                    ? live
                    : EndstoneEntityContainerService.BuildEquipmentSnapshot(cached);
            }

            return cached is null
                ? Array.Empty<ContractEquipmentSnapshot>()
                : EndstoneEntityContainerService.BuildEquipmentSnapshot(cached);
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                exception,
                "The armor stand equipment at death could not be read."
            );
            return Array.Empty<ContractEquipmentSnapshot>();
        }
    }

    private void RememberArmorStandEquipment(Actor actor)
    {
        var service = _entityContainerService;
        if (service is null)
        {
            return;
        }

        try
        {
            if (service.TryReadArmorStand(actor.Handle, out var slots))
            {
                RememberArmorStandSlots(actor.Id, slots);
            }
        }
        catch (Exception exception)
        {
            _logger?.LogDebug(exception, "The armor stand equipment could not be cached.");
        }
    }

    private void RememberArmorStandSlots(long id, EndstoneItemStackSnapshot[] slots)
    {
        if (_armorStandEquipment.Count >= 1024 && !_armorStandEquipment.ContainsKey(id))
        {
            _armorStandEquipment.Clear();
        }

        _armorStandEquipment[id] = slots;
    }

    /// <summary>
    /// Refreshes the armor-stand equipment cache from the live level before a command can remove
    /// or change a stand.
    /// </summary>
    private void SnapshotArmorStands()
    {
        var service = _entityContainerService;
        var plugin = _plugin;
        if (service is null || plugin is null)
        {
            return;
        }

        try
        {
            var level = plugin.Interop.getServer()?.getLevel();
            if (level is null)
            {
                return;
            }

            foreach (var handle in level.getActors())
            {
                if (handle == 0)
                {
                    continue;
                }

                var actor = InteropActor.Borrow(handle);
                if (actor.getType() != ArmorStandActorType)
                {
                    continue;
                }

                if (service.TryReadArmorStand(handle, out var slots))
                {
                    RememberArmorStandSlots(actor.getId(), slots);
                }
            }
        }
        catch (Exception exception)
        {
            _logger?.LogDebug(
                exception,
                "The armor stand equipment snapshots could not be refreshed."
            );
        }
    }

    private bool IsPlayer(Actor actor) =>
        actor.Type == "minecraft:player" || actor.AsPlayer(_scope) is not null;

    private void OnPlayerDeath(NativeEvent native)
    {
        if (native.AsPlayerDeath() is not { Player: { } player } death)
        {
            return;
        }

        var source = death.DamageSource;
        var actor = player.AsActor();
        var attribution = ReadDeathAttribution(source);
        var (world, x, y, z) = ReadPosition(actor);
        var metadata = ReadDeathMetadata(actor);
        _bus?.Publish(
            new ContractDeath(
                actor?.Type ?? "minecraft:player",
                new EndstonePlayerView(player),
                attribution.Killer,
                source?.Type ?? string.Empty,
                world,
                x,
                y,
                z,
                attribution.KillerEntityType,
                attribution.KillerEntityId,
                death.DeathMessage ?? string.Empty,
                death.DeathMessageParameters,
                metadata.EntityId,
                metadata.CustomName,
                metadata.CustomNameVisible
            )
        );
    }

    private void OnPlayerDropItem(NativeEvent native)
    {
        if (native.AsPlayerDropItem() is not { Player: { } player, Item: { } item } drop)
        {
            return;
        }

        var itemType = item.TypeId;
        var amount = item.Amount;
        var meta = ReadItemMeta(item.Data, item.ItemMeta);
        item.Dispose();
        var (world, x, y, z) = ReadPosition(player.AsActor());
        var contract = new ContractDropItem(
            new EndstonePlayerView(player),
            world,
            x,
            y,
            z,
            itemType,
            amount,
            meta
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            drop.Cancel();
        }
    }

    private void OnPlayerPickupItem(NativeEvent native)
    {
        if (native.AsPlayerPickupItem() is not { Player: { } player } pickup)
        {
            return;
        }

        using var item = pickup.Item;
        if (item is null)
        {
            return;
        }

        var itemType = item.TypeId;
        var amount = item.Amount;
        var meta = ReadItemMeta(item.Data, item.ItemMeta);
        var (world, x, y, z) = ReadPosition(player.AsActor());
        var contract = new ContractPickupItem(
            new EndstonePlayerView(player),
            world,
            x,
            y,
            z,
            itemType,
            amount,
            meta
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            pickup.Cancel();
        }
    }

    /// <summary>Reads an item stack's meta into an immutable snapshot and disposes the clone.</summary>
    private static ItemMetaSnapshot ReadItemMeta(int data, InteropItemMeta? meta)
    {
        if (meta is null)
        {
            return data == 0 ? ItemMetaSnapshot.Empty : new ItemMetaSnapshot(data);
        }

        try
        {
            var displayName = meta.hasDisplayName() ? meta.getDisplayName() : null;
            var lore = meta.hasLore() ? meta.getLore() : null;
            return new ItemMetaSnapshot(data, displayName, lore);
        }
        finally
        {
            meta.Dispose();
        }
    }

    private (EndstonePlayerView? Killer, string KillerEntityType, long KillerEntityId) ReadDeathAttribution(
        DamageSource? source
    )
    {
        // Prefer the attributed actor (a projectile's shooter) and fall back to the direct
        // damaging actor, matching the DamageSource.Actor / DamagingActor contract.
        var actor = source?.Actor ?? source?.DamagingActor;
        if (actor is null)
        {
            return (null, string.Empty, 0);
        }

        var killer =
            actor.AsPlayer(_scope) is { } player ? new EndstonePlayerView(player) : null;
        return (killer, actor.Type, actor.Id);
    }

    private (long EntityId, string CustomName, bool CustomNameVisible) ReadDeathMetadata(
        Actor? actor
    )
    {
        if (actor is null)
        {
            return (0, string.Empty, false);
        }

        long entityId = 0;
        try
        {
            entityId = actor.Id;
        }
        catch (Exception exception)
        {
            _logger?.LogDebug(exception, "The dead actor id could not be read.");
        }

        try
        {
            return (
                entityId,
                actor.Name ?? string.Empty,
                actor.IsNameTagAlwaysVisible
            );
        }
        catch (Exception exception)
        {
            _logger?.LogDebug(exception, "The dead actor name metadata could not be read.");
            return (entityId, string.Empty, false);
        }
    }

    private static (string World, int X, int Y, int Z) ReadPosition(Actor? actor)
    {
        if (actor is null)
        {
            return (string.Empty, 0, 0, 0);
        }

        var world = actor.Dimension?.getName() ?? string.Empty;
        using var location = actor.Location;
        if (location is null)
        {
            return (world, 0, 0, 0);
        }

        return (world, location.getBlockX(), location.getBlockY(), location.getBlockZ());
    }

    private static ContractInteractAction MapAction(NativeInteractAction action) =>
        action switch
        {
            NativeInteractAction.LeftClickBlock => ContractInteractAction.LeftClickBlock,
            NativeInteractAction.RightClickBlock => ContractInteractAction.RightClickBlock,
            NativeInteractAction.LeftClickAir => ContractInteractAction.LeftClickAir,
            NativeInteractAction.RightClickAir => ContractInteractAction.RightClickAir,
            _ => throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "Unknown interaction action."
            ),
        };

    internal static ContractBlockFace MapFace(int face) =>
        face switch
        {
            0 => ContractBlockFace.Down,
            1 => ContractBlockFace.Up,
            2 => ContractBlockFace.North,
            3 => ContractBlockFace.South,
            4 => ContractBlockFace.West,
            5 => ContractBlockFace.East,
            _ => ContractBlockFace.Unknown,
        };

    private static ContractBlockSnapshot? ReadBlockSnapshot(Hosihikari.Binding.Endstone.Block? block)
    {
        if (block is null)
        {
            return null;
        }

        using var data = block.Data;
        return new ContractBlockSnapshot(block.X, block.Y, block.Z, block.Type, data?.BlockStates);
    }

    private readonly record struct ItemFrameKey(nint Player, int X, int Y, int Z);

    private readonly record struct ArmorStandKey(nint Player, long ActorId);

    private sealed record ItemFramePending(
        Player Player,
        string World,
        int X,
        int Y,
        int Z,
        string ContainerType,
        string? Facing,
        EndstoneItemStackSnapshot Before
    );
}

internal sealed class EndstonePlayerView(Player player) : IPlayerView
{
    public string Name => player.Name;

    public string Xuid => player.Xuid;

    public object NativeView => player;

    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        player.SendMessage(message);
    }
}

/// <summary>A container player view built from the callback's strings when no live player matched.</summary>
internal sealed class EndstoneContainerPlayerView(string name, string xuid) : IPlayerView
{
    public string Name { get; } = name;

    public string Xuid { get; } = xuid;

    public object? NativeView => null;

    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        throw new NotSupportedException(
            "The player view has no native player to send a message to."
        );
    }
}
