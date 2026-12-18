using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player ran a command.</summary>
public sealed class PlayerCommandEvent : CancellableExtensionEvent
{
    private string _command;

    /// <summary>Creates the event for the command that is about to run.</summary>
    public PlayerCommandEvent(IPlayerView player, string command)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        _command = command ?? throw new ArgumentNullException(nameof(command));
    }

    /// <summary>The player that ran the command.</summary>
    public IPlayerView Player { get; }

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
