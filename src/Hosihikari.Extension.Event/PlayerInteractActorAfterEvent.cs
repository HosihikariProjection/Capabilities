using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player-actor interaction completed (for example the vanilla shear, leash or use ran).</summary>
/// <remarks>
/// Published on the server thread on the tick after a non-cancelled
/// <see cref="PlayerInteractActorEvent"/>, so handlers can observe what the vanilla interaction
/// did. The event is observation-only and cannot cancel anything. The identity fields and the
/// held item snapshot (<see cref="HasItem"/>/<see cref="ItemType"/>) are taken before the
/// interaction; <see cref="Action"/> is classified by comparing the actor's sheared and leashed
/// state before and after it, and <see cref="IsSheared"/>/<see cref="IsLeashed"/> report the
/// state after it. Cancelling the preceding event schedules no after event.
/// </remarks>
public sealed class PlayerInteractActorAfterEvent : ExtensionEvent
{
    /// <summary>Creates the event for an interaction that completed with an actor.</summary>
    public PlayerInteractActorAfterEvent(
        IPlayerView player,
        string actorType,
        long actorId,
        ulong actorRuntimeId,
        string world,
        int x,
        int y,
        int z,
        PlayerInteractActorAction action,
        bool hasItem = false,
        string? itemType = null,
        bool isSheared = false,
        bool isLeashed = false
    )
    {
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "Unknown interaction action."
            );
        }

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
        Action = action;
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

    /// <summary>What the interaction did, classified from the actor's before and after state.</summary>
    public PlayerInteractActorAction Action { get; }

    /// <summary>Whether the actor is sheared after the interaction.</summary>
    public bool IsSheared { get; }

    /// <summary>Whether the actor is leashed after the interaction.</summary>
    public bool IsLeashed { get; }
}
