using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player interacted with an actor (for example right-clicked an entity).</summary>
/// <remarks>
/// The interaction happens before the carrier performs the vanilla interaction. The event carries
/// the clicked actor's identifier, unique id and runtime id, plus the actor's world (dimension)
/// and block coordinates. Cancelling the event asks the carrier not to perform the interaction.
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
        int z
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
}
