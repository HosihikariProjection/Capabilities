using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>An entity is exploding.</summary>
/// <remarks>
/// <para>
/// <see cref="EntityType"/> carries the exploding entity's type identifier, for example
/// <c>minecraft:creeper</c> or <c>minecraft:tnt</c>; <see cref="EntityId"/> is the entity's unique
/// id when the carrier can report it, or <c>0</c> otherwise. <see cref="World"/> and
/// <see cref="X"/> / <see cref="Y"/> / <see cref="Z"/> describe the explosion position in block
/// coordinates: Endstone reports the exploding actor's location; LeviLamina and the self-hosted
/// Bedrock carrier report the position passed to their explosion entry point. Unreadable fields
/// are normalized to an empty world name and zero coordinates.
/// </para>
/// <para>
/// Cancelling asks the carrier not to explode the entity. The affected block list is not part of
/// the contract in this batch; carriers report it later with the remaining block events.
/// </para>
/// </remarks>
public sealed class EntityExplodeEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the exploding entity.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/> or <paramref name="world"/> is <see langword="null"/>.
    /// </exception>
    public EntityExplodeEvent(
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

    /// <summary>The exploding entity's type identifier, or empty when the carrier could not report it.</summary>
    public string EntityType { get; }

    /// <summary>The exploding entity's unique id, or <c>0</c> when the carrier could not report one.</summary>
    public long EntityId { get; }

    /// <summary>The world (dimension) name the explosion happens in.</summary>
    public string World { get; }

    /// <summary>The explosion position's x block coordinate.</summary>
    public int X { get; }

    /// <summary>The explosion position's y block coordinate.</summary>
    public int Y { get; }

    /// <summary>The explosion position's z block coordinate.</summary>
    public int Z { get; }
}
