using Hosihikari.Extension.Abstractions;
using ContractCraftItem = Hosihikari.Extension.Event.CraftItemEvent;
using ContractInventoryClick = Hosihikari.Extension.Event.InventoryClickEvent;
using ContractInventoryClose = Hosihikari.Extension.Event.InventoryCloseEvent;
using ContractInventoryOpen = Hosihikari.Extension.Event.InventoryOpenEvent;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>Turns Endstone inventory gameplay events into bus contract events.</summary>
/// <remarks>
/// The shim reports opened/closed containers, player-inventory slot changes and completed crafts
/// from the BDS gameplay event variant; this service resolves the player view and container block
/// type as needed and publishes the four observation-only contracts. Close events carry the
/// container fields remembered from that player's most recent open. Every failure is logged and
/// swallowed so no exception crosses the native callback.
/// </remarks>
internal sealed class EndstoneInventoryService
{
    private const int KindOpen = 0;
    private const int KindClose = 1;
    private const int KindClick = 2;
    private const int KindCraft = 3;

    private readonly IEndstoneInventoryBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Func<string, string, IPlayerView> _resolvePlayer;
    private readonly Func<string, int, int, int, string> _resolveContainerType;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, OpenContainer> _open = [];
    private int _running;
    private int _stopped;

    internal EndstoneInventoryService(
        IEndstoneInventoryBridge bridge,
        IEventBus bus,
        Func<string, string, IPlayerView> resolvePlayer,
        Func<string, int, int, int, string> resolveContainerType,
        Action<string> log
    )
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(resolvePlayer);
        ArgumentNullException.ThrowIfNull(resolveContainerType);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _resolvePlayer = resolvePlayer;
        _resolveContainerType = resolveContainerType;
        _log = log;
    }

    /// <summary>Attaches the native inventory hook.</summary>
    /// <exception cref="InvalidOperationException">
    /// The hook could not be installed, or the service has already stopped.
    /// </exception>
    internal void Start()
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _stopped) != 0)
            {
                throw new InvalidOperationException("The inventory event service has been stopped.");
            }

            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                throw new InvalidOperationException("The inventory event service is already started.");
            }
        }

        var result = _bridge.Attach(OnRecord);
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            throw new InvalidOperationException(
                $"The inventory event bridge could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }
    }

    /// <summary>Detaches the native inventory hook; idempotent.</summary>
    internal void Stop()
    {
        bool detach;
        lock (_gate)
        {
            detach = Interlocked.Exchange(ref _stopped, 1) == 0;
            if (detach)
            {
                _open.Clear();
            }
        }

        if (!detach)
        {
            return;
        }

        Volatile.Write(ref _running, 0);
        _bridge.Detach();
    }

    private void OnRecord(EndstoneInventoryRecord record)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        try
        {
            switch (record.Kind)
            {
                case KindOpen:
                    PublishOpen(record);
                    break;
                case KindClose:
                    PublishClose(record);
                    break;
                case KindClick:
                    PublishClick(record);
                    break;
                case KindCraft:
                    PublishCraft(record);
                    break;
                default:
                    _log($"Ignoring an inventory event with unknown kind {record.Kind}.");
                    break;
            }
        }
        catch (Exception exception)
        {
            _log($"An inventory event callback threw: {exception}");
        }
    }

    private void PublishOpen(EndstoneInventoryRecord record)
    {
        var player = _resolvePlayer(record.PlayerName, record.PlayerXuid);
        var hasBlock = record.HasBlock;
        var x = hasBlock ? record.X : 0;
        var y = hasBlock ? record.Y : 0;
        var z = hasBlock ? record.Z : 0;
        var containerType = hasBlock
            ? _resolveContainerType(record.World, x, y, z) ?? string.Empty
            : string.Empty;
        // Negative legacy container types are player-owned screens (INVENTORY, NONE), not
        // entity containers; BDS still reports the player's unique id in the owner slot.
        var entityId = hasBlock || record.ContainerTypeId < 0 ? 0 : record.EntityId;
        var key = PlayerKey(record);
        lock (_gate)
        {
            _open[key] = new OpenContainer(
                record.World,
                x,
                y,
                z,
                hasBlock,
                containerType,
                entityId
            );
        }

        _bus.Publish(
            new ContractInventoryOpen(
                player,
                record.World,
                x,
                y,
                z,
                hasBlock,
                containerType,
                entityId
            )
        );
    }

    private void PublishClose(EndstoneInventoryRecord record)
    {
        var player = _resolvePlayer(record.PlayerName, record.PlayerXuid);
        OpenContainer open;
        lock (_gate)
        {
            var key = PlayerKey(record);
            if (!_open.Remove(key, out open))
            {
                open = OpenContainer.None;
            }
        }

        _bus.Publish(
            new ContractInventoryClose(
                player,
                open.World,
                open.X,
                open.Y,
                open.Z,
                open.HasBlock,
                open.ContainerType,
                open.EntityId
            )
        );
    }

    private void PublishClick(EndstoneInventoryRecord record)
    {
        if (record.Slot < 0)
        {
            _log($"Ignoring an inventory slot change with negative slot {record.Slot}.");
            return;
        }

        var player = _resolvePlayer(record.PlayerName, record.PlayerXuid);
        _bus.Publish(
            new ContractInventoryClick(
                player,
                record.World,
                record.Slot,
                record.PreviousItemType,
                record.PreviousAmount,
                record.ItemType,
                record.Amount,
                record.IsQuantityChangedOnly
            )
        );
    }

    private void PublishCraft(EndstoneInventoryRecord record)
    {
        var player = _resolvePlayer(record.PlayerName, record.PlayerXuid);
        var hasBlock = record.HasBlock;
        var x = hasBlock ? record.X : 0;
        var y = hasBlock ? record.Y : 0;
        var z = hasBlock ? record.Z : 0;
        _bus.Publish(
            new ContractCraftItem(
                player,
                record.World,
                x,
                y,
                z,
                hasBlock,
                record.ItemType,
                record.Amount
            )
        );
    }

    private static string PlayerKey(EndstoneInventoryRecord record)
    {
        if (record.PlayerXuid.Length != 0)
        {
            return $"x:{record.PlayerXuid}";
        }

        if (record.PlayerName.Length != 0)
        {
            return $"n:{record.PlayerName}";
        }

        return $"p:{record.Player:x}";
    }

    private readonly record struct OpenContainer(
        string World,
        int X,
        int Y,
        int Z,
        bool HasBlock,
        string ContainerType,
        long EntityId
    )
    {
        internal static OpenContainer None { get; } =
            new(string.Empty, 0, 0, 0, false, string.Empty, 0);
    }
}
