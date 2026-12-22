using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player's game mode is changing.</summary>
/// <remarks>
/// Cancelling asks the carrier to keep the player's current game mode; Endstone reverts the
/// client with an update packet and skips the native change. The target game mode is fixed by
/// the carrier's event; handlers can cancel but not rewrite it.
/// </remarks>
public sealed class PlayerGameModeChangeEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the player whose game mode is changing.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="player"/> is <see langword="null"/>.</exception>
    public PlayerGameModeChangeEvent(IPlayerView player, GameMode newGameMode)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        NewGameMode = newGameMode;
    }

    /// <summary>The player whose game mode is changing.</summary>
    public IPlayerView Player { get; }

    /// <summary>The game mode the player is switching to.</summary>
    public GameMode NewGameMode { get; }
}
