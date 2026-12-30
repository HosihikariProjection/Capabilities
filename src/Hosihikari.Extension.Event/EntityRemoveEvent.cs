using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A non-player entity is being removed from the world.</summary>
/// <remarks>
/// <para>
/// Observation-only: current carriers expose no cancellation on entity removal (Endstone's
/// <c>ActorRemoveEvent</c> is monitoring-only and skips players; LeviLamina's
/// <c>ActorRemovedEvent</c> and the self-hosted Bedrock removal hooks are likewise
/// observation-only). Do not modify the actor inside a handler.
/// </para>
/// <para>
/// <see cref="EntityType"/> carries the carrier's entity identifier, for example
/// <c>minecraft:armor_stand</c>; <see cref="EntityId"/> is the entity's unique id when the
/// carrier can report it, or <c>0</c> otherwise. <see cref="World"/> and <see cref="X"/> /
/// <see cref="Y"/> / <see cref="Z"/> are the removal position in block coordinates, normalized
/// to an empty world name and zero coordinates when the carrier cannot read them.
/// </para>
/// <para>
/// On Endstone a failed, cancelled <see cref="EntitySpawnEvent"/> skips the matching remove
/// event. On carriers that expose a death event, a dying entity may publish both a death event
/// and a remove event; the remove event is not deduplicated against death.
/// </para>
/// </remarks>
public sealed class EntityRemoveEvent : ExtensionEvent
{
    /// <summary>Creates the event for the entity being removed.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/> or <paramref name="world"/> is <see langword="null"/>.
    /// </exception>
    public EntityRemoveEvent(
        string entityType,
        long entityId,
        string world,
        int x,
        int y,
        int z
    )
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        EntityId = entityId;
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>The removed entity's type identifier, or empty when the carrier could not report it.</summary>
    public string EntityType { get; }

    /// <summary>The removed entity's unique id, or <c>0</c> when the carrier could not report one.</summary>
    public long EntityId { get; }

    /// <summary>The world (dimension) name the entity is being removed from.</summary>
    public string World { get; }

    /// <summary>The removal position's x block coordinate.</summary>
    public int X { get; }

    /// <summary>The removal position's y block coordinate.</summary>
    public int Y { get; }

    /// <summary>The removal position's z block coordinate.</summary>
    public int Z { get; }
}
