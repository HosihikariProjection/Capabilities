using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player is being kicked from the server.</summary>
/// <remarks>
/// Cancelling asks the carrier not to kick the player. A handler may replace <see cref="Reason"/>;
/// the adapter writes the replacement back when the carrier exposes a writable reason (Endstone
/// does).
/// </remarks>
public sealed class PlayerKickEvent : CancellableExtensionEvent
{
    private string _reason;

    /// <summary>Creates the event for the player being kicked.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="player"/> or <paramref name="reason"/> is <see langword="null"/>.
    /// </exception>
    public PlayerKickEvent(IPlayerView player, string reason)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        _reason = reason ?? throw new ArgumentNullException(nameof(reason));
    }

    /// <summary>The player being kicked.</summary>
    public IPlayerView Player { get; }

    /// <summary>The kick reason; a replacement is shown to the player.</summary>
    public string Reason
    {
        get => _reason;
        set => _reason = value ?? throw new ArgumentNullException(nameof(value));
    }
}
