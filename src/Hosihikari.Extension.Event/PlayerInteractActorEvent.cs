using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player interacted with an actor (for example right-clicked an entity).</summary>
/// <remarks>
/// The interaction happens before the carrier performs the vanilla interaction. The event carries
/// the clicked actor's identifier, unique id and runtime id, plus the actor's world (dimension)
/// and block coordinates. It also snapshots the player's held item (<see cref="HasItem"/> and
/// <see cref="ItemType"/>) and the actor's pre-interaction sheared and leashed state. Cancelling
/// the event asks the carrier not to perform the interaction and schedules no
/// <see cref="PlayerInteractActorAfterEvent"/>.
/// </remarks>
public sealed class PlayerInteractActorEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for an interaction with an actor.</summary>
    public PlayerInteractActorEvent(
        IPlayerView player,
        string actorType,
        long actorId,
        ulong actorRuntimeId,
        string world,
        int x,
        int y,
        int z,
        bool hasItem = false,
        string? itemType = null,
        bool isSheared = false,
        bool isLeashed = false
    )
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        ActorType = actorType ?? throw new ArgumentNullException(nameof(actorType));
        ActorId = actorId;
        ActorRuntimeId = actorRuntimeId;
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        HasItem = hasItem;
        ItemType = hasItem ? itemType ?? string.Empty : string.Empty;
        IsSheared = isSheared;
        IsLeashed = isLeashed;
    }

    /// <summary>The player that interacted.</summary>
    public IPlayerView Player { get; }

    /// <summary>The clicked actor's identifier, for example <c>minecraft:zombie</c>.</summary>
    public string ActorType { get; }

    /// <summary>The clicked actor's unique id.</summary>
    public long ActorId { get; }

    /// <summary>The clicked actor's runtime id.</summary>
    public ulong ActorRuntimeId { get; }

    /// <summary>The world (dimension) name the actor is in.</summary>
    public string World { get; }

    /// <summary>The actor's block x coordinate.</summary>
    public int X { get; }

    /// <summary>The actor's block y coordinate.</summary>
    public int Y { get; }

    /// <summary>The actor's block z coordinate.</summary>
    public int Z { get; }

    /// <summary>Whether the player held an item at the time of the interaction.</summary>
    public bool HasItem { get; }

    /// <summary>
    /// The held item's identifier, for example <c>minecraft:shears</c>; empty when the player
    /// held no item or the carrier did not report one.
    /// </summary>
    public string ItemType { get; }

    /// <summary>Whether the actor was sheared before the interaction.</summary>
    public bool IsSheared { get; }

    /// <summary>Whether the actor was leashed before the interaction.</summary>
    public bool IsLeashed { get; }
}
