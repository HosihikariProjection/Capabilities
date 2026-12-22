namespace Hosihikari.Extension.Event;

/// <summary>
/// The state change a player-actor interaction produced, inferred from the actor's state before
/// and after the interaction.
/// </summary>
/// <remarks>
/// The adapter compares the actor's sheared and leashed state before and after the vanilla
/// interaction: not sheared to sheared is <see cref="Shear"/>, not leashed to leashed is
/// <see cref="Leash"/>, and leashed to not leashed is <see cref="Unleash"/>. Everything else,
/// including interactions that leave both states unchanged, is <see cref="Generic"/>.
/// </remarks>
public enum PlayerInteractActorAction
{
    /// <summary>The interaction left the actor's sheared and leashed state unchanged.</summary>
    Generic = 0,

    /// <summary>The interaction sheared the actor.</summary>
    Shear = 1,

    /// <summary>The interaction leashed the actor.</summary>
    Leash = 2,

    /// <summary>The interaction unleashed the actor.</summary>
    Unleash = 3,
}
