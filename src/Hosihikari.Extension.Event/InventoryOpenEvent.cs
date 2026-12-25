using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player opened a container.</summary>
/// <remarks>
/// An observation-only event: current carriers cannot cancel the open. For a block container
/// (<see cref="HasBlock"/> is <see langword="true"/>) the coordinates describe the container
/// block and <see cref="ContainerType"/> is its block identifier (for example
/// <c>minecraft:chest</c>) when the carrier could resolve it. For an entity container the
/// coordinates are zero, <see cref="EntityId"/> is the entity's unique id and the container type
/// stays empty. The player's own inventory screen has zero coordinates, no block and zero
/// <see cref="EntityId"/>. On this line Endstone publishes the event from the BDS
/// opened-container gameplay event; LeviLamina and the self-hosted Bedrock carrier do not
/// publish it yet.
/// </remarks>
public sealed class InventoryOpenEvent : ExtensionEvent
{
    /// <summary>Creates the event for the opened container.</summary>
    public InventoryOpenEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        bool hasBlock,
        string containerType,
        long entityId = 0
    )
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = hasBlock ? x : 0;
        Y = hasBlock ? y : 0;
        Z = hasBlock ? z : 0;
        HasBlock = hasBlock;
        ContainerType = containerType ?? throw new ArgumentNullException(nameof(containerType));
        EntityId = entityId;
    }

    /// <summary>The player that opened the container.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the player was in.</summary>
    public string World { get; }

    /// <summary>The container block's x coordinate; zero when <see cref="HasBlock"/> is false.</summary>
    public int X { get; }

    /// <summary>The container block's y coordinate; zero when <see cref="HasBlock"/> is false.</summary>
    public int Y { get; }

    /// <summary>The container block's z coordinate; zero when <see cref="HasBlock"/> is false.</summary>
    public int Z { get; }

    /// <summary>Whether the opened container is a block container at <see cref="X"/>/<see cref="Y"/>/<see cref="Z"/>.</summary>
    public bool HasBlock { get; }

    /// <summary>
    /// The container block's identifier, for example <c>minecraft:chest</c>; empty for an
    /// entity container or when the carrier could not resolve it.
    /// </summary>
    public string ContainerType { get; }

    /// <summary>
    /// The opened entity container's unique id, or <c>0</c> for a block container, the player's
    /// own inventory screen, or when unknown.
    /// </summary>
    public long EntityId { get; }
}
