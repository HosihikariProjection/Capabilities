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
/// <see cref="EntityId"/>, <see cref="CustomName"/> and <see cref="CustomNameVisible"/> describe
/// the dead actor itself; carriers that cannot expose them leave the defaults (<c>0</c>, empty,
/// <see langword="false"/>). <see cref="Equipment"/> lists the occupied equipment slots the
/// carrier observed at death (CoreProtect armor-stand order: feet <c>0</c> through off hand
/// <c>5</c>); Endstone fills it for armor stands, while the other carriers and non-armor-stand
/// deaths leave it empty.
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
        IReadOnlyList<string>? deathMessageParameters = null,
        long entityId = 0,
        string? customName = null,
        bool customNameVisible = false,
        IReadOnlyList<EntityEquipmentSnapshot>? equipment = null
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
        EntityId = entityId;
        CustomName = customName ?? string.Empty;
        CustomNameVisible = customNameVisible;
        Equipment =
            equipment is { Count: > 0 }
                ? new ReadOnlyCollection<EntityEquipmentSnapshot>(
                    new List<EntityEquipmentSnapshot>(equipment)
                )
                : Array.Empty<EntityEquipmentSnapshot>();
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

    /// <summary>
    /// The dead entity's unique id, or <c>0</c> when the carrier could not report one.
    /// </summary>
    /// <remarks>
    /// Current carriers populate this from the dead actor on Endstone only; LeviLamina and the
    /// self-hosted Bedrock carrier leave it <c>0</c>.
    /// </remarks>
    public long EntityId { get; }

    /// <summary>
    /// The dead actor's custom name (name tag) as the carrier reports it, or empty when the
    /// entity is unnamed or the carrier does not expose it.
    /// </summary>
    /// <remarks>
    /// Current carriers populate this from the dead actor on Endstone only; LeviLamina and the
    /// self-hosted Bedrock carrier leave it empty.
    /// </remarks>
    public string CustomName { get; }

    /// <summary>
    /// Whether the dead actor's name tag is always visible, or <see langword="false"/> when it
    /// is not or the carrier does not expose it.
    /// </summary>
    /// <remarks>
    /// Matches the carrier's "always show name tag" flag (Endstone's
    /// <c>isNameTagAlwaysVisible</c>). Current carriers populate this on Endstone only;
    /// LeviLamina and the self-hosted Bedrock carrier leave it <see langword="false"/>.
    /// </remarks>
    public bool CustomNameVisible { get; }

    /// <summary>
    /// The occupied equipment slots the carrier observed at death, ordered by slot; empty when
    /// the carrier reported none or does not expose equipment.
    /// </summary>
    /// <remarks>
    /// Endstone snapshots the six armor-stand equipment slots in CoreProtect order (feet
    /// <c>0</c>, legs <c>1</c>, chest <c>2</c>, head <c>3</c>, main hand <c>4</c>, off hand
    /// <c>5</c>) when an armor stand dies or is removed; LeviLamina and the self-hosted Bedrock
    /// carrier leave the list empty.
    /// </remarks>
    public IReadOnlyList<EntityEquipmentSnapshot> Equipment { get; }
}
