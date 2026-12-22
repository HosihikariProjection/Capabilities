using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>An entity is about to take damage.</summary>
/// <remarks>
/// <see cref="Player"/> is set when the damaged entity is a player and <see langword="null"/>
/// for a non-player mob; <see cref="EntityType"/> carries the carrier's entity identifier in
/// both cases. <see cref="DamageType"/> uses the same snake_case identifiers as
/// <see cref="EntityDeathEvent.DamageType"/>.
/// <para>
/// <see cref="Attacker"/> is the player credited with the damage when the carrier's damage
/// source names one, while <see cref="AttackerEntityType"/> / <see cref="AttackerEntityId"/>
/// identify the attributed entity (a projectile's shooter) first and its direct damaging entity
/// second, matching <see cref="EntityDeathEvent.Killer"/>'s attribution rule. Environmental or
/// unattributed damage leaves all three empty or <see langword="null"/>.
/// </para>
/// <para>
/// A handler may lower or raise <see cref="Damage"/>; the carrier writes the replacement value
/// back to its damage amount. Cancelling asks the carrier not to apply the damage at all.
/// </para>
/// </remarks>
public sealed class EntityDamageEvent : CancellableExtensionEvent
{
    private float _damage;

    /// <summary>Creates the event for the damaged entity.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/>, <paramref name="damageType"/> or <paramref name="world"/>
    /// is <see langword="null"/>.
    /// </exception>
    public EntityDamageEvent(
        string entityType,
        IPlayerView? player,
        IPlayerView? attacker,
        string damageType,
        float damage,
        string world,
        int x,
        int y,
        int z,
        string attackerEntityType = "",
        long attackerEntityId = 0
    )
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        Player = player;
        Attacker = attacker;
        DamageType = damageType ?? throw new ArgumentNullException(nameof(damageType));
        _damage = damage;
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        AttackerEntityType = attackerEntityType ?? string.Empty;
        AttackerEntityId = attackerEntityId;
    }

    /// <summary>The damaged entity's type identifier, for example <c>minecraft:zombie</c>.</summary>
    public string EntityType { get; }

    /// <summary>The damaged player, or <see langword="null"/> for a non-player mob.</summary>
    public IPlayerView? Player { get; }

    /// <summary>The player credited with the damage, or <see langword="null"/> when none did.</summary>
    public IPlayerView? Attacker { get; }

    /// <summary>The damage type identifier, or empty when the carrier supplied none.</summary>
    public string DamageType { get; }

    /// <summary>The damage amount; changes are written back to the carrier.</summary>
    public float Damage
    {
        get => _damage;
        set => _damage = value;
    }

    /// <summary>The world (dimension) name the damaged entity is in.</summary>
    public string World { get; }

    /// <summary>The damaged entity's x coordinate.</summary>
    public int X { get; }

    /// <summary>The damaged entity's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The damaged entity's z coordinate.</summary>
    public int Z { get; }

    /// <summary>
    /// The attacker entity's type identifier (player or non-player), or empty when the carrier
    /// named no entity source.
    /// </summary>
    /// <remarks>
    /// Resolved from the damage source's attributed entity first (a projectile's shooter), then
    /// its direct damaging entity, matching <see cref="Attacker"/>.
    /// </remarks>
    public string AttackerEntityType { get; }

    /// <summary>
    /// The attacker entity's unique id, or <c>0</c> when the carrier named no entity source or
    /// the id is unavailable.
    /// </summary>
    public long AttackerEntityId { get; }
}
