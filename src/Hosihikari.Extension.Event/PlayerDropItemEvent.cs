using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player is about to drop an item.</summary>
/// <remarks>
/// Cancelling the event asks the carrier not to drop the item. <see cref="Meta"/> carries the
/// item metadata the carrier can read (data value, custom display name and lore) as an immutable
/// snapshot. <see cref="Slot"/> is the carrier's source slot when it reports one; Endstone,
/// LeviLamina and the self-hosted Bedrock bridge report <c>-1</c> (unknown). LeviLamina publishes
/// this event through the shim's native <c>Player::$drop</c> hook and reads its metadata from the
/// borrowed projected stack.
/// </remarks>
public sealed class PlayerDropItemEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the item stack that is about to be dropped.</summary>
    public PlayerDropItemEvent(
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

    /// <summary>The player dropping the item.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the player was in.</summary>
    public string World { get; }

    /// <summary>The player's x coordinate.</summary>
    public int X { get; }

    /// <summary>The player's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The player's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The dropped item's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; }

    /// <summary>The number of items in the dropped stack.</summary>
    public int Amount { get; }

    /// <summary>The dropped stack's metadata snapshot; empty when the carrier reported none.</summary>
    public ItemMetaSnapshot Meta { get; }

    /// <summary>
    /// The player-inventory source slot when the carrier reports one, or <c>-1</c> when unknown.
    /// </summary>
    public int Slot { get; }
}
