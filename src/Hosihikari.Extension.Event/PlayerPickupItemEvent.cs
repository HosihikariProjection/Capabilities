using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player is about to pick up an item.</summary>
/// <remarks>
/// Cancelling the event asks the carrier not to pick the item up. <see cref="Meta"/> carries the
/// item metadata the carrier can read (data value, custom display name and lore) as an immutable
/// snapshot. <see cref="Slot"/> is the carrier's favored destination slot when it reports one
/// (LeviLamina and the self-hosted Bedrock bridge report their native favored slot, which is a
/// hint rather than the final slot); Endstone reports <c>-1</c> (unknown).
/// </remarks>
public sealed class PlayerPickupItemEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the item stack that is about to be picked up.</summary>
    public PlayerPickupItemEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string itemType,
        int amount,
        ItemMetaSnapshot? meta = null,
        int slot = -1
    )
    {
        if (slot < -1)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown slot value.");
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
        Meta = meta ?? ItemMetaSnapshot.Empty;
        Slot = slot;
    }

    /// <summary>The player picking the item up.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the player was in.</summary>
    public string World { get; }

    /// <summary>The player's x coordinate.</summary>
    public int X { get; }

    /// <summary>The player's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The player's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The picked-up item's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; }

    /// <summary>The number of items in the picked-up stack.</summary>
    public int Amount { get; }

    /// <summary>The picked-up stack's metadata snapshot; empty when the carrier reported none.</summary>
    public ItemMetaSnapshot Meta { get; }

    /// <summary>
    /// The carrier's favored destination slot when reported, or <c>-1</c> when unknown.
    /// </summary>
    public int Slot { get; }
}
