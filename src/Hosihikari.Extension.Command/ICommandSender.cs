using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Command;

/// <summary>Who a command was run by.</summary>
/// <remarks>
/// Name-only identity: a sender may be the console, a command block or a wrapper, none of which
/// are players. <see cref="Player"/> is what a reply should be addressed to when it is not null.
/// </remarks>
public interface ICommandSender
{
    /// <summary>The name the carrier reports for the sender.</summary>
    string Name { get; }

    /// <summary>The player behind the sender, or <see langword="null"/> for a non-player origin.</summary>
    IPlayerView? Player { get; }
}
