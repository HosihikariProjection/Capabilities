using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player finished crafting an item.</summary>
/// <remarks>
/// An observation-only event published after the crafting result was produced. When the carrier
/// reports a crafting block position, <see cref="HasBlock"/> is <see langword="true"/> and the
/// coordinates describe it; for inventory crafting the coordinates are zero and
/// <see cref="HasBlock"/> is <see langword="false"/>. On this line Endstone publishes the event
/// from the BDS <c>PlayerCraftRecipeAfterEvent</c> gameplay event; LeviLamina and the
/// self-hosted Bedrock carrier do not publish it yet.
/// </remarks>
public sealed class CraftItemEvent : ExtensionEvent
{
    /// <summary>Creates the event for the crafted item stack.</summary>
    public CraftItemEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        bool hasBlock,
        string itemType,
        int amount
    )
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = hasBlock ? x : 0;
        Y = hasBlock ? y : 0;
        Z = hasBlock ? z : 0;
        HasBlock = hasBlock;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
    }

    /// <summary>The player that crafted the item.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the player was in.</summary>
    public string World { get; }

    /// <summary>The crafting block's x coordinate; zero when <see cref="HasBlock"/> is false.</summary>
    public int X { get; }

    /// <summary>The crafting block's y coordinate; zero when <see cref="HasBlock"/> is false.</summary>
    public int Y { get; }

    /// <summary>The crafting block's z coordinate; zero when <see cref="HasBlock"/> is false.</summary>
    public int Z { get; }

    /// <summary>Whether the craft happened at a reported block position.</summary>
    public bool HasBlock { get; }

    /// <summary>The crafted stack's identifier, for example <c>minecraft:oak_planks</c>.</summary>
    public string ItemType { get; }

    /// <summary>The number of items in the crafted stack.</summary>
    public int Amount { get; }
}
