using Hosihikari.Extension.Abstractions;
using ContractContainerAction = Hosihikari.Extension.Event.ContainerTransactionAction;
using ContractEntityContainer = Hosihikari.Extension.Event.EntityContainerTransactionEvent;
using ContractEquipmentSnapshot = Hosihikari.Extension.Event.EntityEquipmentSnapshot;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>One net stack change between two entity-container snapshots.</summary>
internal readonly record struct EndstoneContainerChange(
    int Slot,
    string ItemType,
    int Amount,
    ContractContainerAction Action
);

/// <summary>
/// Reads entity-owned containers through the shim and publishes their stack changes as bus
/// contract events.
/// </summary>
/// <remarks>
/// Armor stand equipment uses the six CoreProtect slots (feet 0 through off hand 5); an item
/// frame holds one item in slot 0. Snapshots are diffed with the same rules as block container
/// transactions: a same-type count change reports the delta, and a swap reports the old stack
/// removed followed by the new stack added. Every native failure is logged and turned into a
/// skip so no exception crosses a native callback.
/// </remarks>
internal sealed class EndstoneEntityContainerService
{
    /// <summary>The number of equipment slots an armor stand exposes.</summary>
    internal const int ArmorStandSlotCount = 6;

    /// <summary>The slot index item frame transactions use.</summary>
    internal const int ItemFrameSlot = 0;

    private readonly IEndstoneEntityContainerBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Action<string> _log;

    internal EndstoneEntityContainerService(
        IEndstoneEntityContainerBridge bridge,
        IEventBus bus,
        Action<string> log
    )
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _log = log;
    }

    /// <summary>Reads the item held by an item frame at the given block.</summary>
    /// <returns>
    /// <see langword="true"/> when the read succeeded or the block entity is gone (reported as
    /// empty); <see langword="false"/> when the carrier could not answer.
    /// </returns>
    internal bool TryReadItemFrame(
        string world,
        int x,
        int y,
        int z,
        out EndstoneItemStackSnapshot item
    )
    {
        item = EndstoneItemStackSnapshot.Empty;
        try
        {
            var status = _bridge.ReadItemFrame(world, x, y, z, out item);
            switch (status)
            {
                case EndstoneEntityContainerStatus.Ok:
                    return true;
                case EndstoneEntityContainerStatus.NotFound:
                    item = EndstoneItemStackSnapshot.Empty;
                    return true;
                default:
                    _log(
                        $"The item frame at {x},{y},{z} in '{world}' could not be read ({status}): {Detail()}."
                    );
                    return false;
            }
        }
        catch (Exception exception)
        {
            _log($"The item frame at {x},{y},{z} in '{world}' could not be read: {exception}");
            return false;
        }
    }

    /// <summary>Reads all six armor-stand equipment slots in CoreProtect order.</summary>
    internal bool TryReadArmorStand(
        nint actor,
        out EndstoneItemStackSnapshot[] slots
    )
    {
        slots = new EndstoneItemStackSnapshot[ArmorStandSlotCount];
        try
        {
            for (var slot = 0; slot < ArmorStandSlotCount; slot++)
            {
                var status = _bridge.ReadEquipment(actor, slot, out var item);
                if (status != EndstoneEntityContainerStatus.Ok)
                {
                    _log(
                        $"The armor stand equipment slot {slot} could not be read ({status}): {Detail()}."
                    );
                    return false;
                }

                slots[slot] = item;
            }

            return true;
        }
        catch (Exception exception)
        {
            _log($"The armor stand equipment could not be read: {exception}");
            return false;
        }
    }

    /// <summary>Publishes the changes between two item-frame snapshots.</summary>
    internal void PublishItemFrameChange(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string containerType,
        string? facing,
        EndstoneItemStackSnapshot before,
        EndstoneItemStackSnapshot after
    )
    {
        EndstoneItemStackSnapshot[] beforeSlots = [NormalizeFrame(before)];
        EndstoneItemStackSnapshot[] afterSlots = [NormalizeFrame(after)];
        foreach (var change in ComputeChanges(beforeSlots, afterSlots))
        {
            _bus.Publish(
                new ContractEntityContainer(
                    player,
                    world,
                    x,
                    y,
                    z,
                    containerType,
                    0,
                    0,
                    containerType,
                    change.Slot,
                    change.ItemType,
                    change.Amount,
                    change.Action,
                    facing
                )
            );
        }
    }

    /// <summary>Publishes the changed slots between two armor-stand equipment snapshots.</summary>
    internal void PublishArmorStandChanges(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string actorType,
        long actorId,
        ulong actorRuntimeId,
        string containerType,
        IReadOnlyList<EndstoneItemStackSnapshot> before,
        IReadOnlyList<EndstoneItemStackSnapshot> after
    )
    {
        foreach (var change in ComputeChanges(before, after))
        {
            _bus.Publish(
                new ContractEntityContainer(
                    player,
                    world,
                    x,
                    y,
                    z,
                    actorType,
                    actorId,
                    actorRuntimeId,
                    containerType,
                    change.Slot,
                    change.ItemType,
                    change.Amount,
                    change.Action
                )
            );
        }
    }

    /// <summary>Builds the occupied-slot equipment list carried by a death event.</summary>
    internal static IReadOnlyList<ContractEquipmentSnapshot> BuildEquipmentSnapshot(
        IReadOnlyList<EndstoneItemStackSnapshot> slots
    )
    {
        var equipment = new List<ContractEquipmentSnapshot>();
        for (var slot = 0; slot < slots.Count; slot++)
        {
            if (slots[slot].HasItem)
            {
                equipment.Add(
                    new ContractEquipmentSnapshot(slot, slots[slot].ItemType, slots[slot].Amount)
                );
            }
        }

        return equipment;
    }

    /// <summary>Diffs two same-sized container snapshots into net stack changes.</summary>
    internal static IReadOnlyList<EndstoneContainerChange> ComputeChanges(
        IReadOnlyList<EndstoneItemStackSnapshot> before,
        IReadOnlyList<EndstoneItemStackSnapshot> after
    )
    {
        if (before.Count != after.Count)
        {
            throw new ArgumentException("The snapshots must have the same slot count.");
        }

        var changes = new List<EndstoneContainerChange>();
        for (var slot = 0; slot < before.Count; slot++)
        {
            var from = before[slot];
            var to = after[slot];
            var hasFrom = from.HasItem;
            var hasTo = to.HasItem;
            if (!hasFrom && !hasTo)
            {
                continue;
            }

            if (hasFrom && hasTo && string.Equals(from.ItemType, to.ItemType, StringComparison.Ordinal))
            {
                var delta = to.Amount - from.Amount;
                if (delta > 0)
                {
                    changes.Add(
                        new EndstoneContainerChange(
                            slot,
                            to.ItemType,
                            delta,
                            ContractContainerAction.Added
                        )
                    );
                }
                else if (delta < 0)
                {
                    changes.Add(
                        new EndstoneContainerChange(
                            slot,
                            from.ItemType,
                            -delta,
                            ContractContainerAction.Removed
                        )
                    );
                }
            }
            else if (hasFrom && hasTo)
            {
                changes.Add(
                    new EndstoneContainerChange(
                        slot,
                        from.ItemType,
                        from.Amount,
                        ContractContainerAction.Removed
                    )
                );
                changes.Add(
                    new EndstoneContainerChange(
                        slot,
                        to.ItemType,
                        to.Amount,
                        ContractContainerAction.Added
                    )
                );
            }
            else if (hasTo)
            {
                changes.Add(
                    new EndstoneContainerChange(
                        slot,
                        to.ItemType,
                        to.Amount,
                        ContractContainerAction.Added
                    )
                );
            }
            else
            {
                changes.Add(
                    new EndstoneContainerChange(
                        slot,
                        from.ItemType,
                        from.Amount,
                        ContractContainerAction.Removed
                    )
                );
            }
        }

        return changes;
    }

    private static EndstoneItemStackSnapshot NormalizeFrame(EndstoneItemStackSnapshot item) =>
        item.HasItem ? new EndstoneItemStackSnapshot(item.ItemType, 1) : EndstoneItemStackSnapshot.Empty;

    private string Detail() => _bridge.LastError() ?? "no detail";
}
