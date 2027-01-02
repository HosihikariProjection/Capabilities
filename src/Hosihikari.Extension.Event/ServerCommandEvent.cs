namespace Hosihikari.Extension.Event;

/// <summary>The server console is about to run a command.</summary>
/// <remarks>
/// <para>
/// Endstone publishes this from its native <c>ServerCommandEvent</c> for the dedicated server
/// console; LeviLamina publishes it from the loader's <c>ExecutingCommandEvent</c> for the
/// dedicated server origin only; the self-hosted Bedrock carrier publishes it from an event
/// bridge version 10 record for native console origins when the shim reports them (the native
/// hook is pending). <see cref="SenderName"/> is the name the carrier reports for the console
/// (<c>Server</c> on all three). Command-block origins are not part of this batch.
/// </para>
/// <para>
/// A replacement written to <see cref="Command"/> is dispatched by the carrier; cancelling stops
/// the command. The line is reported in the carrier's raw form: Endstone's console passes a
/// leading <c>/</c> and a trailing space, and accepts a replacement with or without the slash.
/// </para>
/// </remarks>
public sealed class ServerCommandEvent : CancellableExtensionEvent
{
    private string _command;

    /// <summary>Creates the event for the command that is about to run.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="senderName"/> or <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    public ServerCommandEvent(string senderName, string command)
    {
        SenderName = senderName ?? throw new ArgumentNullException(nameof(senderName));
        _command = command ?? throw new ArgumentNullException(nameof(command));
    }

    /// <summary>The console sender's name as the carrier reports it.</summary>
    public string SenderName { get; }

    /// <summary>
    /// The command line. A handler may replace it; the adapter writes the replacement back to the
    /// carrier's dispatcher. Cancelling the event stops the command.
    /// </summary>
    public string Command
    {
        get => _command;
        set => _command = value ?? throw new ArgumentNullException(nameof(value));
    }
}
