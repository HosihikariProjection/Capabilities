namespace Hosihikari.Extension.Abstractions;

/// <summary>A carrier-neutral view of a player.</summary>
/// <remarks>
/// The view is valid only for the callback that handed it out; it is not a handle to keep.
/// Carriers that cannot supply a field return an empty string rather than hiding it.
/// </remarks>
public interface IPlayerView
{
    /// <summary>The player's name as the server reports it.</summary>
    string Name { get; }

    /// <summary>The player's Xbox user id, or an empty string when the carrier has none.</summary>
    /// <remarks>
    /// LeviLamina's <c>getXuid()</c> is a pure virtual whose symbol the carrier does not export,
    /// so the LLAPI view reaches it through the virtual mirror the surface exposes instead.
    /// </remarks>
    string Xuid { get; }

    /// <summary>
    /// The carrier's own player object (its Idiomatic type). Reading it makes the caller
    /// carrier-specific; <see langword="null"/> when the adapter did not supply one.
    /// </summary>
    object? NativeView { get; }

    /// <summary>Sends a plain chat line to the player.</summary>
    /// <param name="message">The line to send.</param>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException">
    /// The view does not implement player messages.
    /// </exception>
    /// <remarks>
    /// The default member keeps existing implementers source- and binary-compatible; every
    /// carrier-supplied view overrides it. A custom view that does not override fails loudly
    /// instead of dropping the line.
    /// </remarks>
    void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        throw new NotSupportedException("The player view does not support sending messages.");
    }
}
