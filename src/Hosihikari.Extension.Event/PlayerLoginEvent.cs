using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player is attempting to log in.</summary>
/// <remarks>
/// Cancelling asks the carrier to reject the login. <see cref="KickMessage"/> is shown to the
/// player when the login is rejected; a handler may replace it, and the adapter writes the
/// replacement back when the carrier exposes a writable message (Endstone does).
/// </remarks>
public sealed class PlayerLoginEvent : CancellableExtensionEvent
{
    private string _kickMessage;

    /// <summary>Creates the event for the player logging in.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="player"/> or <paramref name="kickMessage"/> is <see langword="null"/>.
    /// </exception>
    public PlayerLoginEvent(IPlayerView player, string kickMessage = "")
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        _kickMessage = kickMessage ?? throw new ArgumentNullException(nameof(kickMessage));
    }

    /// <summary>The player attempting to log in.</summary>
    public IPlayerView Player { get; }

    /// <summary>The message shown when the login is rejected; a replacement is used.</summary>
    public string KickMessage
    {
        get => _kickMessage;
        set => _kickMessage = value ?? throw new ArgumentNullException(nameof(value));
    }
}
