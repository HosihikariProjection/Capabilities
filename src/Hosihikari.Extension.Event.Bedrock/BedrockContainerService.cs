using Hosihikari.Extension.Abstractions;
using ContractContainer = Hosihikari.Extension.Event.ContainerTransactionEvent;
using ContractContainerAction = Hosihikari.Extension.Event.ContainerTransactionAction;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>Turns the Bedrock container bridge records into bus contract events.</summary>
/// <remarks>
/// Before the shim executes a transaction it reports every container-side change together; this
/// service publishes one <see cref="ContainerTransactionChangingEvent"/> per transaction and
/// writes the handler's cancel decision and quantity replacements back to the shim. After a
/// successful <c>InventoryTransaction::executeFull</c> the shim reports each container-side stack
/// change; this service publishes one <see cref="ContractContainer"/> per record. Unreadable
/// container coordinates or block types still publish with zero coordinates and an empty
/// container type. Every failure is logged and swallowed so no exception crosses the native
/// callback.
/// </remarks>
internal sealed class BedrockContainerService
{
    private const int ActionAdded = 0;
    private const int ActionRemoved = 1;

    private readonly IBedrockContainerBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Func<nint, int, int, int, string> _resolveContainerType;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private int _running;
    private int _stopped;

    internal BedrockContainerService(
        IBedrockContainerBridge bridge,
        IEventBus bus,
        Func<nint, int, int, int, string> resolveContainerType,
        Action<string> log
    )
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(resolveContainerType);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _resolveContainerType = resolveContainerType;
        _log = log;
    }

    /// <summary>Attaches the native container hooks.</summary>
    /// <exception cref="InvalidOperationException">
    /// The hooks could not be installed, or the service has already stopped.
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

    /// <summary>Detaches the native container hooks; idempotent.</summary>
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

    private void OnRecord(BedrockContainerRecord record)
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
                record.Player,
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

    private void OnChanging(BedrockContainerTransactionRecord record)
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
                record.Player,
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
        nint playerPointer,
        string playerName,
        string playerXuid,
        string world,
        bool hasBlock,
        int x,
        int y,
        int z
    )
    {
        var player = new BedrockPlayerView(playerPointer, playerName, playerXuid);
        if (!hasBlock)
        {
            return (player, world, 0, 0, 0, string.Empty);
        }

        string containerType;
        try
        {
            containerType = _resolveContainerType(playerPointer, x, y, z) ?? string.Empty;
        }
        catch (Exception exception)
        {
            _log($"A container type lookup threw: {exception}");
            containerType = string.Empty;
        }

        return (player, world, x, y, z, containerType);
    }
}
