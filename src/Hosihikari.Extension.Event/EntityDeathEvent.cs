using System.Collections.ObjectModel;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>An entity died, either a mob or a player.</summary>
/// <remarks>
/// Player deaths carry the dead player in <see cref="Player"/> and the player's actor type in
/// <see cref="EntityType"/>; mob deaths leave <see cref="Player"/> <see langword="null"/>.
/// <see cref="Killer"/> is the player that inflicted the killing damage, when the carrier's
/// damage source names one; environmental or non-player damage leaves it <see langword="null"/>.
/// <see cref="KillerEntityType"/> / <see cref="KillerEntityId"/> identify the attributed killer
/// entity (player or non-player) chosen with the same attributed-then-direct order, so a mob or
/// projectile shooter is still visible when the killer is not a player.
/// <para>
/// Death events are observation-only on every current carrier: Endstone's
/// <c>ActorDeathEvent</c>/<c>PlayerDeathEvent</c>, LeviLamina's <c>MobDieEvent</c>/<c>PlayerDieEvent</c>
/// and the self-hosted <c>Mob::die</c>/<c>Player::die</c> hooks cannot be cancelled, and none of
/// them reports drops or experience, so the contract carries no cancellation or drop/experience
/// payload on this line.
/// </para>
/// </remarks>
public sealed class EntityDeathEvent : ExtensionEvent
{
    /// <summary>Creates the event for the entity that died.</summary>
    public EntityDeathEvent(
        string entityType,
        IPlayerView? player,
        IPlayerView? killer,
        string damageType,
        string world,
        int x,
        int y,
        int z,
        string killerEntityType = "",
        long killerEntityId = 0,
        string deathMessage = "",
        IReadOnlyList<string>? deathMessageParameters = null
    )
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        Player = player;
        Killer = killer;
        DamageType = damageType ?? throw new ArgumentNullException(nameof(damageType));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        KillerEntityType = killerEntityType ?? string.Empty;
        KillerEntityId = killerEntityId;
        DeathMessage = deathMessage ?? string.Empty;
        DeathMessageParameters =
            deathMessageParameters is { Count: > 0 }
                ? new ReadOnlyCollection<string>(new List<string>(deathMessageParameters))
                : Array.Empty<string>();
    }

    /// <summary>The dead entity's type identifier, for example <c>minecraft:zombie</c>.</summary>
    public string EntityType { get; }

    /// <summary>The player that died, or <see langword="null"/> for a mob death.</summary>
    public IPlayerView? Player { get; }

    /// <summary>The player that killed the entity, or <see langword="null"/> when none did.</summary>
    public IPlayerView? Killer { get; }

    /// <summary>
    /// The killing entity's type identifier (player or non-player), or empty when the carrier
    /// named no entity source.
    /// </summary>
    /// <remarks>
    /// Resolved from the damage source's attributed entity first (a projectile's shooter), then
    /// its direct damaging entity, matching <see cref="Killer"/>. A player killer reports
    /// <c>minecraft:player</c>; environmental damage leaves it empty.
    /// </remarks>
    public string KillerEntityType { get; }

    /// <summary>
    /// The killing entity's unique id, or <c>0</c> when the carrier named no entity source or the
    /// id is unavailable.
    /// </summary>
    public long KillerEntityId { get; }

    /// <summary>The damage type identifier, or empty when the carrier supplied none.</summary>
    public string DamageType { get; }

    /// <summary>The world (dimension) name the entity died in.</summary>
    public string World { get; }

    /// <summary>The entity's x coordinate.</summary>
    public int X { get; }

    /// <summary>The entity's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The entity's z coordinate.</summary>
    public int Z { get; }

    /// <summary>
    /// The death message text for a player death: a literal message or a translation key such as
    /// <c>death.attack.mob</c>, or empty when the carrier reports none or the death is a mob
    /// death.
    /// </summary>
    /// <remarks>
    /// The message is reported as the carrier supplies it, not translated; use
    /// <see cref="DeathMessageParameters"/> for the translation parameters in the same order.
    /// </remarks>
    public string DeathMessage { get; }

    /// <summary>
    /// The translation parameters for <see cref="DeathMessage"/>, in carrier order; empty when
    /// the message is literal, absent or the carrier reports no parameters.
    /// </summary>
    public IReadOnlyList<string> DeathMessageParameters { get; }
}
