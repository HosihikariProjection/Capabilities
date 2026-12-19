using System.Globalization;
using InteropActorDamageSource = Hosihikari.Binding.LeviLamina.Interop.ActorDamageSource;
using InteropDamageCause = Hosihikari.Binding.LeviLamina.Interop.SharedTypes.Legacy.ActorDamageCause;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>Maps LeviLamina's native enum values onto the contract's strings.</summary>
/// <remarks>
/// The world names match the raw dimension names the Endstone carrier reports
/// (<c>Overworld</c>/<c>Nether</c>/<c>TheEnd</c>); the damage type strings match the snake_case
/// identifiers the Endstone carrier reports for the same damage cause.
/// </remarks>
internal static class LeviLaminaEventMapping
{
    internal static string WorldName(int dimension) =>
        dimension switch
        {
            0 => "Overworld",
            1 => "Nether",
            2 => "TheEnd",
            _ => dimension.ToString(CultureInfo.InvariantCulture),
        };

    internal static string DamageTypeName(InteropActorDamageSource? source) =>
        source is null ? string.Empty : DamageTypeName(source.mCause);

    internal static string DamageTypeName(int cause) =>
        (InteropDamageCause)cause switch
        {
            InteropDamageCause.None => "none",
            InteropDamageCause.Override => "override",
            InteropDamageCause.Contact => "contact",
            InteropDamageCause.EntityAttack => "entity_attack",
            InteropDamageCause.Projectile => "projectile",
            InteropDamageCause.Suffocation => "suffocation",
            InteropDamageCause.Fall => "fall",
            InteropDamageCause.Fire => "fire",
            InteropDamageCause.FireTick => "fire_tick",
            InteropDamageCause.Lava => "lava",
            InteropDamageCause.Drowning => "drowning",
            InteropDamageCause.BlockExplosion => "block_explosion",
            InteropDamageCause.EntityExplosion => "entity_explosion",
            InteropDamageCause.Void => "void",
            InteropDamageCause.SelfDestruct => "self_destruct",
            InteropDamageCause.Magic => "magic",
            InteropDamageCause.Wither => "wither",
            InteropDamageCause.Starve => "starve",
            InteropDamageCause.Anvil => "anvil",
            InteropDamageCause.Thorns => "thorns",
            InteropDamageCause.FallingBlock => "falling_block",
            InteropDamageCause.Piston => "piston",
            InteropDamageCause.FlyIntoWall => "fly_into_wall",
            InteropDamageCause.Magma => "magma",
            InteropDamageCause.Fireworks => "fireworks",
            InteropDamageCause.Lightning => "lightning",
            InteropDamageCause.Charging => "charging",
            InteropDamageCause.Temperature => "temperature",
            InteropDamageCause.Freezing => "freezing",
            InteropDamageCause.Stalactite => "stalactite",
            InteropDamageCause.Stalagmite => "stalagmite",
            InteropDamageCause.RamAttack => "ram_attack",
            InteropDamageCause.SonicBoom => "sonic_boom",
            InteropDamageCause.Campfire => "campfire",
            InteropDamageCause.SoulCampfire => "soul_campfire",
            InteropDamageCause.MaceSmash => "mace_smash",
            InteropDamageCause.All => "all",
            _ => string.Empty,
        };
}
