using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player finished consuming an item.</summary>
/// <remarks>
/// Cancelling asks the carrier not to apply the item's effect and not to remove it from the
/// player's inventory. The item is reported as a snapshot of its type and stack amount, plus the
/// hand used; replacing the item stack is left to the carrier.
/// </remarks>
public sealed class PlayerItemConsumeEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the consumed item stack.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="player"/> or <paramref name="itemType"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="hand"/> is not a known hand.</exception>
    public PlayerItemConsumeEvent(
        IPlayerView player,
        string itemType,
        int amount,
        PlayerHand hand
    )
    {
        if (!Enum.IsDefined(hand))
        {
            throw new ArgumentOutOfRangeException(nameof(hand), hand, "Unknown player hand.");
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
        Hand = hand;
    }

    /// <summary>The player consuming the item.</summary>
    public IPlayerView Player { get; }

    /// <summary>The consumed stack's item identifier, for example <c>minecraft:apple</c>.</summary>
    public string ItemType { get; }

    /// <summary>The number of items in the consumed stack.</summary>
    public int Amount { get; }

    /// <summary>The hand used to consume the item.</summary>
    public PlayerHand Hand { get; }
}
