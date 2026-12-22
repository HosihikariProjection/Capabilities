using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player respawned.</summary>
/// <remarks>
/// Observation-only: neither Endstone's nor LeviLamina's respawn event is cancellable or exposes
/// a spawn location. LeviLamina publishes only when the respawning player's health is at or
/// below zero, matching its loader hook.
/// </remarks>
public sealed class PlayerRespawnEvent : ExtensionEvent
{
    /// <summary>Creates the event for the player that respawned.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="player"/> is <see langword="null"/>.</exception>
    public PlayerRespawnEvent(IPlayerView player) =>
        Player = player ?? throw new ArgumentNullException(nameof(player));

    /// <summary>The player that respawned.</summary>
    public IPlayerView Player { get; }
}
