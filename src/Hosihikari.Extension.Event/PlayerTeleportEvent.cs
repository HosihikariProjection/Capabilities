using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player is being teleported.</summary>
/// <remarks>
/// Cancelling asks the carrier to keep the player at <see cref="From"/>. A handler may replace
/// <see cref="From"/> or <see cref="To"/>; the adapter writes replacements back when the carrier
/// exposes writable locations (Endstone does; a replacement destination teleports the player
/// there). The world name of a replacement location is informational: the carrier keeps the
/// player's current dimension and applies the position and rotation. Endstone's teleport hook
/// forwards only the destination coordinates to the native teleport, so the adapter applies a
/// changed destination rotation to the player before the teleport proceeds; cancelling keeps the
/// position but does not roll back a rotation already applied by the triggering command, and the
/// event's <see cref="From"/> already carries that rotation.
/// </remarks>
public sealed class PlayerTeleportEvent : CancellableExtensionEvent
{
    private PlayerLocation _from;
    private PlayerLocation _to;

    /// <summary>Creates the event for the teleport.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="player"/>, <paramref name="from"/> or <paramref name="to"/> is
    /// <see langword="null"/>.
    /// </exception>
    public PlayerTeleportEvent(IPlayerView player, PlayerLocation from, PlayerLocation to)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        _from = from ?? throw new ArgumentNullException(nameof(from));
        _to = to ?? throw new ArgumentNullException(nameof(to));
    }

    /// <summary>The player being teleported.</summary>
    public IPlayerView Player { get; }

    /// <summary>The location the player is teleported from.</summary>
    public PlayerLocation From
    {
        get => _from;
        set => _from = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>The location the player is teleported to; a replacement is used instead.</summary>
    public PlayerLocation To
    {
        get => _to;
        set => _to = value ?? throw new ArgumentNullException(nameof(value));
    }
}
