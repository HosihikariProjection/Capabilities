using System.Numerics;

namespace Hosihikari.Extension.Event;

/// <summary>A living mob is receiving knockback.</summary>
/// <remarks>
/// <para>
/// <see cref="EntityType"/> and <see cref="EntityId"/> identify the mob receiving the knockback;
/// <see cref="World"/> and <see cref="X"/> / <see cref="Y"/> / <see cref="Z"/> are its position
/// in block coordinates. <see cref="SourceEntityType"/> and <see cref="SourceEntityId"/> name the
/// actor that caused the knockback when the carrier reports one; they stay empty and <c>0</c>
/// otherwise. <see cref="Knockback"/> is a read-only delta snapshot and is zero when the carrier
/// cannot report it.
/// </para>
/// <para>
/// Endstone publishes from its native <c>ActorKnockbackEvent</c> (living mobs); LeviLamina and
/// the self-hosted Bedrock carrier publish from their knockback entry points through the native
/// bridges when the hooks are available. Unreadable fields are normalized to an empty world name,
/// zero coordinates and a zero vector.
/// </para>
/// <para>
/// Cancelling asks the carrier to suppress the knockback (Endstone zeroes the applied position
/// delta; the other carriers skip the hooked entry point). Replacing the vector is not exposed in
/// this batch.
/// </para>
/// </remarks>
public sealed class EntityKnockbackEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the mob receiving knockback.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/> or <paramref name="world"/> is <see langword="null"/>.
    /// </exception>
    public EntityKnockbackEvent(
        string entityType,
        long entityId,
        string world,
        int x,
        int y,
        int z,
        string sourceEntityType = "",
        long sourceEntityId = 0,
        Vector3 knockback = default
    )
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        EntityId = entityId;
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        SourceEntityType = sourceEntityType ?? string.Empty;
        SourceEntityId = sourceEntityId;
        Knockback = knockback;
    }

    /// <summary>The knocked-back entity's type identifier, or empty when the carrier could not report it.</summary>
    public string EntityType { get; }

    /// <summary>The knocked-back entity's unique id, or <c>0</c> when the carrier could not report one.</summary>
    public long EntityId { get; }

    /// <summary>The world (dimension) name the entity is in.</summary>
    public string World { get; }

    /// <summary>The entity's x block coordinate.</summary>
    public int X { get; }

    /// <summary>The entity's y block coordinate.</summary>
    public int Y { get; }

    /// <summary>The entity's z block coordinate.</summary>
    public int Z { get; }

    /// <summary>The source entity's type identifier, or empty when no actor caused the knockback.</summary>
    public string SourceEntityType { get; }

    /// <summary>The source entity's unique id, or <c>0</c> when no source was reported.</summary>
    public long SourceEntityId { get; }

    /// <summary>The knockback delta snapshot, or zero when the carrier could not report it.</summary>
    public Vector3 Knockback { get; }
}
