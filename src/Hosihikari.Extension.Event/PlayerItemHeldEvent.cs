using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player changed the held hotbar slot.</summary>
/// <remarks>
/// Cancelling asks the carrier to restore the previous slot (<see cref="PreviousSlot"/>).
/// Slot indices are the carrier's hotbar indices (<c>0</c> through <c>8</c> on Bedrock).
/// Endstone raises this event only for the <c>mob_equipment</c> packet (not
/// <c>player_hotbar</c>), and an accepted slot reaches the native held slot on a following
/// movement input tick.
/// </remarks>
public sealed class PlayerItemHeldEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the held-slot change.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="player"/> is <see langword="null"/>.</exception>
    public PlayerItemHeldEvent(IPlayerView player, int previousSlot, int newSlot)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        PreviousSlot = previousSlot;
        NewSlot = newSlot;
    }

    /// <summary>The player changing the held slot.</summary>
    public IPlayerView Player { get; }

    /// <summary>The previously selected hotbar slot index.</summary>
    public int PreviousSlot { get; }

    /// <summary>The newly selected hotbar slot index.</summary>
    public int NewSlot { get; }
}
