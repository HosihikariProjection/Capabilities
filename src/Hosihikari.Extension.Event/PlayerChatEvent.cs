using System.Collections.ObjectModel;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player sent a chat message.</summary>
/// <remarks>
/// <see cref="Format"/> and <see cref="Recipients"/> are filled when the carrier exposes them:
/// Endstone reports its native format string (default <c>&lt;{0}&gt; {1}</c>) and the recipient
/// players; the LeviLamina and self-hosted Bedrock adapters expose neither, so both are empty
/// there. A handler may replace <see cref="Message"/> and <see cref="Format"/>; the adapter writes
/// them back when the carrier exposes writable fields. <see cref="Recipients"/> is a read-only
/// snapshot.
/// </remarks>
public sealed class PlayerChatEvent : CancellableExtensionEvent
{
    private string _message;
    private string _format;
    private readonly IReadOnlyList<IPlayerView> _recipients;

    /// <summary>Creates the event for the message that was sent.</summary>
    public PlayerChatEvent(
        IPlayerView player,
        string message,
        string? format = null,
        IReadOnlyList<IPlayerView>? recipients = null
    )
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        _message = message ?? throw new ArgumentNullException(nameof(message));
        _format = format ?? string.Empty;
        _recipients = CopyRecipients(recipients);
    }

    /// <summary>The player that sent the message.</summary>
    public IPlayerView Player { get; }

    /// <summary>
    /// The message. A handler may replace it; the adapter writes the replacement back to the
    /// carrier when the carrier exposes a writable message.
    /// </summary>
    public string Message
    {
        get => _message;
        set => _message = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// The chat format string, for example <c>&lt;{0}&gt; {1}</c>, or empty when the carrier does
    /// not report one.
    /// </summary>
    /// <remarks>
    /// The carrier formats the player name as <c>{0}</c> and the message as <c>{1}</c>. A handler
    /// may replace the format; the adapter writes it back when the carrier exposes a writable
    /// format (Endstone does). On carriers without a format it is ignored on write-back.
    /// </remarks>
    public string Format
    {
        get => _format;
        set => _format = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// The players that will receive the message in carrier order; empty when the carrier does
    /// not report a recipient list.
    /// </summary>
    public IReadOnlyList<IPlayerView> Recipients => _recipients;

    private static IReadOnlyList<IPlayerView> CopyRecipients(IReadOnlyList<IPlayerView>? recipients)
    {
        if (recipients is null || recipients.Count == 0)
        {
            return Array.Empty<IPlayerView>();
        }

        var copy = new IPlayerView[recipients.Count];
        for (var index = 0; index < copy.Length; index++)
        {
            copy[index] =
                recipients[index]
                ?? throw new ArgumentException("Recipients cannot contain null.", nameof(recipients));
        }

        return new ReadOnlyCollection<IPlayerView>(copy);
    }
}
