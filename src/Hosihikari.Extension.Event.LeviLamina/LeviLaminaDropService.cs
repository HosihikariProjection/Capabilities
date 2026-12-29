using Hosihikari.Binding;
using Hosihikari.Binding.LeviLamina.Interop;
using Hosihikari.Carrier.LeviLamina;
using Hosihikari.Extension.Abstractions;
using ContractDrop = Hosihikari.Extension.Event.PlayerDropItemEvent;
using InteropItemStack = Hosihikari.Binding.LeviLamina.Interop.ItemStack;
using InteropItemStackBase = Hosihikari.Binding.LeviLamina.Interop.ItemStackBase;
using InteropPlayer = Hosihikari.Binding.LeviLamina.Interop.Player;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>Turns the LeviLamina native drop hook into a bus contract event.</summary>
/// <remarks>
/// The shim calls back before <c>Player::$drop</c> runs with borrowed player and item pointers.
/// The service reads the projected stack's type, count, data, custom name and lore and the
/// player's dimension and floored position, publishes <see cref="ContractDrop"/> and writes a
/// handler's cancel decision back so the shim skips the native drop. Optional metadata and
/// position reads are guarded individually: a read that throws logs and leaves that field at its
/// default so the event still publishes. Every other failure is logged and swallowed, with the
/// cancel decision reset to allow, so no exception crosses the native boundary.
/// </remarks>
internal sealed class LeviLaminaDropService
{
    private readonly ILeviLaminaDropBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Action<string> _log;
    private readonly Func<LeviLaminaDropRecord, ContractDrop?> _map;
    private readonly Lock _gate = new();
    private int _running;
    private int _stopped;

    internal LeviLaminaDropService(
        ILeviLaminaDropBridge bridge,
        IEventBus bus,
        Action<string> log,
        Func<LeviLaminaDropRecord, ContractDrop?>? map = null
    )
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _log = log;
        _map = map ?? MapNative;
    }

    /// <summary>Installs the native drop hook.</summary>
    /// <exception cref="InvalidOperationException">
    /// The hook could not be installed, or the service has already stopped.
    /// </exception>
    internal void Start()
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _stopped) != 0)
            {
                throw new InvalidOperationException("The drop event service has been stopped.");
            }

            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                throw new InvalidOperationException("The drop event service is already started.");
            }
        }

        var result = _bridge.Attach(OnRecord);
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            throw new InvalidOperationException(
                $"The LeviLamina drop bridge could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }
    }

    /// <summary>Removes the native drop hook; idempotent.</summary>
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

    private void OnRecord(LeviLaminaDropRecord record)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        record.Cancel = false;
        try
        {
            var contract = _map(record);
            if (contract is null)
            {
                return;
            }

            _bus.Publish(contract);
            if (contract.IsCancelled)
            {
                record.Cancel = true;
            }
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina drop callback threw: {exception}");
            record.Cancel = false;
        }
    }

    private ContractDrop? MapNative(LeviLaminaDropRecord record)
    {
        var player = InteropPlayer.Borrow(record.Player);
        var item = InteropItemStack.Borrow(record.Item).AsItemStackBase();
        if (item is null)
        {
            return null;
        }

        var itemType = item.getTypeName();
        var amount = (int)item.mCount;
        var meta = new ItemMetaSnapshot(
            ReadData(item),
            ReadDisplayName(item),
            ReadLore(item)
        );
        var (world, x, y, z) = ReadPosition(player);
        return new ContractDrop(
            new LeviLaminaPlayerView(player),
            world,
            x,
            y,
            z,
            itemType,
            amount,
            meta,
            -1
        );
    }

    private int ReadData(InteropItemStackBase item)
    {
        try
        {
            return item.getAuxValue();
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina drop item data read threw: {exception}");
            return 0;
        }
    }

    private string? ReadDisplayName(InteropItemStackBase item)
    {
        try
        {
            var displayName = item.getCustomName();
            return displayName.Length == 0 ? null : displayName;
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina drop item display name read threw: {exception}");
            return null;
        }
    }

    private string[] ReadLore(InteropItemStackBase item)
    {
        try
        {
            return item.getCustomLore();
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina drop item lore read threw: {exception}");
            return [];
        }
    }

    private (string World, int X, int Y, int Z) ReadPosition(InteropPlayer player)
    {
        try
        {
            return EventPublisherComponent.ReadPosition(player.AsActor());
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina drop position read threw: {exception}");
            return (string.Empty, 0, 0, 0);
        }
    }
}
