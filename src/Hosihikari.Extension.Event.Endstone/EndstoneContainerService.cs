using Hosihikari.Extension.Abstractions;
using ContractContainer = Hosihikari.Extension.Event.ContainerTransactionEvent;
using ContractContainerAction = Hosihikari.Extension.Event.ContainerTransactionAction;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>Turns completed container transactions into bus contract events.</summary>
/// <remarks>
/// The shim reports each container-side stack change after a successful
/// <c>InventoryTransaction::executeFull</c>; this service resolves the player view, maps the
/// action and publishes one <see cref="ContractContainer"/> per record. Unreadable container
/// coordinates still publish with zero coordinates and an empty container type. Every failure
/// is logged and swallowed so no exception crosses the native callback.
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

        var result = _bridge.Attach(OnRecord);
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
            ContractContainerAction action;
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

            var player = _resolvePlayer(record.PlayerName, record.PlayerXuid);
            var hasBlock = record.HasBlock;
            var x = hasBlock ? record.X : 0;
            var y = hasBlock ? record.Y : 0;
            var z = hasBlock ? record.Z : 0;
            var containerType = hasBlock
                ? _resolveContainerType(record.World, x, y, z) ?? string.Empty
                : string.Empty;
            _bus.Publish(
                new ContractContainer(
                    player,
                    record.World,
                    x,
                    y,
                    z,
                    record.ItemType,
                    record.Amount,
                    action,
                    containerType,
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
}
