namespace Hosihikari.Extension.Event;

/// <summary>An immutable snapshot of one occupied entity equipment slot.</summary>
/// <remarks>
/// Slots follow the CoreProtect armor-stand order: feet <c>0</c>, legs <c>1</c>, chest <c>2</c>,
/// head <c>3</c>, main hand <c>4</c>, off hand <c>5</c>. Only occupied slots are included in a
/// death event's equipment list.
/// </remarks>
public sealed class EntityEquipmentSnapshot
{
    /// <summary>Creates a snapshot of an occupied equipment slot.</summary>
    public EntityEquipmentSnapshot(int slot, string itemType, int amount)
    {
        if (slot < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "The slot cannot be negative.");
        }

        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                amount,
                "The amount cannot be negative."
            );
        }

        Slot = slot;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
    }

    /// <summary>The equipment slot index, in CoreProtect armor-stand order.</summary>
    public int Slot { get; }

    /// <summary>The item identifier, for example <c>minecraft:iron_helmet</c>.</summary>
    public string ItemType { get; }

    /// <summary>The stack count in the slot.</summary>
    public int Amount { get; }
}
