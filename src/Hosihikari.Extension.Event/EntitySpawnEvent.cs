namespace Hosihikari.Extension.Event;

/// <summary>A non-player entity is being spawned into a world.</summary>
/// <remarks>
/// <para>
/// <see cref="EntityType"/> carries the carrier's entity identifier, for example
/// <c>minecraft:zombie</c>; <see cref="EntityId"/> is the entity's unique id when the carrier can
/// report it before or during the spawn, or <c>0</c> when it cannot. <see cref="World"/> and
/// <see cref="X"/> / <see cref="Y"/> / <see cref="Z"/> are the spawn position in block
/// coordinates, normalized to an empty world name and zero coordinates when the carrier cannot
/// read them.
/// </para>
/// <para>
/// Carrier coverage is layered in the first version: Endstone's <c>ActorSpawnEvent</c> covers every
/// non-player actor; LeviLamina's <c>SpawningMobEvent</c> and the self-hosted Bedrock
/// <c>Spawner::spawnMob</c> hook cover only the mob spawn path, not every actor spawn (for example
/// some command or projectile spawns). The LeviLamina event may report an empty
/// <see cref="EntityType"/> and an <see cref="EntityId"/> of <c>0</c> because the actor does not
/// exist yet when the spawn is about to happen.
/// </para>
/// <para>
/// Cancelling asks the carrier not to spawn the entity. Endstone writes the flag back to its
/// cancellable native event; LeviLamina and the self-hosted Bedrock carrier write the cancellation
/// back through their spawn entry points.
/// </para>
/// </remarks>
public sealed class EntitySpawnEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the entity about to spawn.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/> or <paramref name="world"/> is <see langword="null"/>.
    /// </exception>
    public EntitySpawnEvent(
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

    /// <summary>The spawning entity's type identifier, or empty when the carrier could not report it.</summary>
    public string EntityType { get; }

    /// <summary>The spawning entity's unique id, or <c>0</c> when the carrier could not report one.</summary>
    public long EntityId { get; }

    /// <summary>The world (dimension) name the entity is spawning in.</summary>
    public string World { get; }

    /// <summary>The spawn position's x block coordinate.</summary>
    public int X { get; }

    /// <summary>The spawn position's y block coordinate.</summary>
    public int Y { get; }

    /// <summary>The spawn position's z block coordinate.</summary>
    public int Z { get; }
}
