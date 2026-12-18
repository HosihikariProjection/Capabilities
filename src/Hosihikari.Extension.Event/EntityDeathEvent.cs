using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>An entity died, either a mob or a player.</summary>
/// <remarks>
/// Player deaths carry the dead player in <see cref="Player"/> and the player's actor type in
/// <see cref="EntityType"/>; mob deaths leave <see cref="Player"/> <see langword="null"/>.
/// <see cref="Killer"/> is the player that inflicted the killing damage, when the carrier's
/// damage source names one; environmental or non-player damage leaves it <see langword="null"/>.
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
        int z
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
    }

    /// <summary>The dead entity's type identifier, for example <c>minecraft:zombie</c>.</summary>
    public string EntityType { get; }

    /// <summary>The player that died, or <see langword="null"/> for a mob death.</summary>
    public IPlayerView? Player { get; }

    /// <summary>The player that killed the entity, or <see langword="null"/> when none did.</summary>
    public IPlayerView? Killer { get; }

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
}
