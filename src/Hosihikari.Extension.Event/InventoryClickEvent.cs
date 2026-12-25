using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player's inventory slot changed.</summary>
/// <remarks>
/// An observation-only event reporting one player-inventory slot change as the carrier observed
/// it. Endstone publishes it from the BDS <c>PlayerInventoryItemChangeEvent</c> gameplay event,
/// which reports the previous and new stacks, the slot number and whether only the quantity
/// changed; it is a per-slot inventory change rather than a raw click packet. Container-side
/// transfers still publish <see cref="ContainerTransactionEvent"/> or
/// <see cref="EntityContainerTransactionEvent"/>. LeviLamina and the self-hosted Bedrock carrier
/// do not publish this event yet.
/// </remarks>
public sealed class InventoryClickEvent : ExtensionEvent
{
    /// <summary>Creates the event for the changed player-inventory slot.</summary>
    public InventoryClickEvent(
        IPlayerView player,
        string world,
        int slot,
        string previousItemType,
        int previousAmount,
        string itemType,
        int amount,
        bool isQuantityChangedOnly = false
    )
    {
        if (slot < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "The slot cannot be negative.");
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        Slot = slot;
        PreviousItemType =
            previousItemType ?? throw new ArgumentNullException(nameof(previousItemType));
        PreviousAmount = previousAmount;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
        IsQuantityChangedOnly = isQuantityChangedOnly;
    }

    /// <summary>The player whose inventory slot changed.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the player was in.</summary>
    public string World { get; }

    /// <summary>The changed player-inventory slot index.</summary>
    public int Slot { get; }

    /// <summary>
    /// The item identifier that occupied the slot before the change, or empty when the slot was
    /// empty.
    /// </summary>
    public string PreviousItemType { get; }

    /// <summary>The stack count in the slot before the change, or <c>0</c> when it was empty.</summary>
    public int PreviousAmount { get; }

    /// <summary>
    /// The item identifier in the slot after the change, or empty when the slot became empty.
    /// </summary>
    public string ItemType { get; }

    /// <summary>The stack count in the slot after the change, or <c>0</c> when it became empty.</summary>
    public int Amount { get; }

    /// <summary>Whether the change only adjusted the stack count in the slot.</summary>
    public bool IsQuantityChangedOnly { get; }
}
