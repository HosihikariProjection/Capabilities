using Hosihikari.Extension.Abstractions;
using ContractContainer = Hosihikari.Extension.Event.ContainerTransactionEvent;
using ContractContainerAction = Hosihikari.Extension.Event.ContainerTransactionAction;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>Turns container transactions into bus contract events.</summary>
/// <remarks>
/// Before the shim executes a transaction it reports every container-side change together; this
/// service publishes one <see cref="ContainerTransactionChangingEvent"/> per transaction and
/// writes the handler's cancel decision and quantity replacements back to the shim. After a
/// successful <c>InventoryTransaction::executeFull</c> the shim reports each container-side stack
/// change; this service resolves the player view, maps the action and publishes one
/// <see cref="ContractContainer"/> per record. Unreadable container coordinates still publish with
/// zero coordinates and an empty container type. Every failure is logged and swallowed so no
/// exception crosses the native callback.
/// </remarks>
internal sealed class EndstoneContainerService
{
    private const int ActionAdded = 0;
    private const int ActionRemoved = 1;

    private readonly IEndstoneContainerBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Func<string, string, IPlayerView> _resolvePlayer;
    private readonly Func<string, int, int, int, string> _resolveContainerType;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private int _running;
    private int _stopped;

    internal EndstoneContainerService(
        IEndstoneContainerBridge bridge,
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

    /// <summary>Attaches the native container hook.</summary>
    /// <exception cref="InvalidOperationException">
    /// The hook could not be installed, or the service has already stopped.
    /// </exception>
    internal void Start()
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _stopped) != 0)
            {
                throw new InvalidOperationException("The container event service has been stopped.");
            }

            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                throw new InvalidOperationException("The container event service is already started.");
            }
        }

        var result = _bridge.Attach(OnRecord, OnChanging);
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            throw new InvalidOperationException(
                $"The container transaction bridge could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }
    }

    /// <summary>Detaches the native container hook; idempotent.</summary>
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

    private void OnRecord(EndstoneContainerRecord record)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        try
        {
            ContainerTransactionAction action;
            switch (record.Action)
            {
                case ActionAdded:
                    action = ContractContainerAction.Added;
                    break;
                case ActionRemoved:
                    action = ContractContainerAction.Removed;
                    break;
                default:
                    _log($"Ignoring a container transaction with unknown action {record.Action}.");
                    return;
            }

            var fields = ResolveFields(
                record.PlayerName,
                record.PlayerXuid,
                record.World,
                record.HasBlock,
                record.X,
                record.Y,
                record.Z
            );
            _bus.Publish(
                new ContractContainer(
                    fields.Player,
                    fields.World,
                    fields.X,
                    fields.Y,
                    fields.Z,
                    record.ItemType,
                    record.Amount,
                    action,
                    fields.ContainerType,
                    record.Slot,
                    record.PlayerSlot,
                    record.Meta
                )
            );
        }
        catch (Exception exception)
        {
            _log($"A container transaction callback threw: {exception}");
        }
    }

    private void OnChanging(EndstoneContainerTransactionRecord record)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        try
        {
            var mapped = new ContainerTransactionChange?[record.Changes.Count];
            var changes = new List<ContainerTransactionChange>(record.Changes.Count);
            for (var index = 0; index < record.Changes.Count; index++)
            {
                var change = record.Changes[index];
                if (change.Amount < 1)
                {
                    _log($"Ignoring a container transaction change with amount {change.Amount}.");
                    continue;
                }

                ContainerTransactionAction action;
                switch (change.Action)
                {
                    case ActionAdded:
                        action = ContractContainerAction.Added;
                        break;
                    case ActionRemoved:
                        action = ContractContainerAction.Removed;
                        break;
                    default:
                        _log(
                            $"Ignoring a container transaction change with unknown action {change.Action}."
                        );
                        continue;
                }

                var mappedChange = new ContainerTransactionChange(
                    change.ItemType,
                    change.Amount,
                    action,
                    change.Slot,
                    change.PlayerSlot,
                    change.Meta
                );
                mapped[index] = mappedChange;
                changes.Add(mappedChange);
            }

            if (changes.Count == 0)
            {
                return;
            }

            var fields = ResolveFields(
                record.PlayerName,
                record.PlayerXuid,
                record.World,
                record.HasBlock,
                record.X,
                record.Y,
                record.Z
            );
            var contract = new ContainerTransactionChangingEvent(
                fields.Player,
                fields.World,
                fields.X,
                fields.Y,
                fields.Z,
                fields.ContainerType,
                changes
            );
            _bus.Publish(contract);
            record.Cancel = contract.IsCancelled;
            for (var index = 0; index < mapped.Length; index++)
            {
                if (mapped[index] is { } change)
                {
                    record.Changes[index].WriteAmount = change.Amount;
                }
            }
        }
        catch (Exception exception)
        {
            _log($"A container transaction before-execution callback threw: {exception}");
            record.Cancel = false;
            foreach (var change in record.Changes)
            {
                change.WriteAmount = change.Amount;
            }
        }
    }

    private (IPlayerView Player, string World, int X, int Y, int Z, string ContainerType) ResolveFields(
        string playerName,
        string playerXuid,
        string world,
        bool hasBlock,
        int x,
        int y,
        int z
    )
    {
        var player = _resolvePlayer(playerName, playerXuid);
        if (!hasBlock)
        {
            return (player, world, 0, 0, 0, string.Empty);
        }

        var containerType = _resolveContainerType(world, x, y, z) ?? string.Empty;
        return (player, world, x, y, z, containerType);
    }
}
