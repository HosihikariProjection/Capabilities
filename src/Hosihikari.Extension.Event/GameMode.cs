namespace Hosihikari.Extension.Event;

/// <summary>A player's game mode.</summary>
/// <remarks>
/// The values match Endstone's <c>GameMode</c> one to one. A carrier that does not report game
/// modes leaves events that mention them unavailable rather than guessing a value.
/// </remarks>
public enum GameMode
{
    /// <summary>Normal survival gameplay.</summary>
    Survival = 0,

    /// <summary>Creative mode with flight and unrestricted building.</summary>
    Creative = 1,

    /// <summary>Adventure mode with limited block interaction.</summary>
    Adventure = 2,

    /// <summary>Spectator mode: invisible and able to fly through blocks.</summary>
    Spectator = 3,
}
