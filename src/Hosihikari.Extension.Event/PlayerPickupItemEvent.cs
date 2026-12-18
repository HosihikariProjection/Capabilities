using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player is about to pick up an item.</summary>
/// <remarks>Cancelling the event asks the carrier not to pick the item up.</remarks>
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
        int amount
    )
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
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
}
