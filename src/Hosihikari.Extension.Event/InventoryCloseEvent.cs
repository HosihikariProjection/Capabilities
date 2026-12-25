using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player closed a container.</summary>
/// <remarks>
/// An observation-only event: current carriers cannot cancel the close. Endstone reports only
/// the player on the native closed-container event, so the adapter carries the container fields
/// remembered from the player's most recent <see cref="InventoryOpenEvent"/>. When no open was
/// observed, <see cref="World"/> and <see cref="ContainerType"/> are empty, the coordinates are
/// zero, <see cref="HasBlock"/> is <see langword="false"/> and <see cref="EntityId"/> is zero.
/// LeviLamina and the self-hosted Bedrock carrier do not publish this event yet.
/// </remarks>
public sealed class InventoryCloseEvent : ExtensionEvent
{
    /// <summary>Creates the event for the closed container.</summary>
    public InventoryCloseEvent(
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

    /// <summary>The player that closed the container.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name remembered from the open, or empty when unknown.</summary>
    public string World { get; }

    /// <summary>The container block's x coordinate remembered from the open; zero when unknown.</summary>
    public int X { get; }

    /// <summary>The container block's y coordinate remembered from the open; zero when unknown.</summary>
    public int Y { get; }

    /// <summary>The container block's z coordinate remembered from the open; zero when unknown.</summary>
    public int Z { get; }

    /// <summary>Whether the closed container was a block container remembered from the open.</summary>
    public bool HasBlock { get; }

    /// <summary>
    /// The container block's identifier remembered from the open; empty when unknown or for an
    /// entity container.
    /// </summary>
    public string ContainerType { get; }

    /// <summary>
    /// The closed entity container's unique id remembered from the open, or <c>0</c> when
    /// unknown or for a block container or the player's own inventory screen.
    /// </summary>
    public long EntityId { get; }
}
