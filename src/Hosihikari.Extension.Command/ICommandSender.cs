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

    /// <summary>Whether the sender is an in-world actor. Players are actors; the console is not.</summary>
    /// <remarks>
    /// The name-only origins (console, command block, wrappers) answer false. Use this to tell an
    /// <c>execute as</c> entity origin apart from the console when <see cref="Player"/> is null.
    /// </remarks>
    bool IsActor { get; }

    /// <summary>The trust level the carrier gives the sender.</summary>
    /// <remarks>
    /// The console is at least <see cref="CommandPermission.Host"/> on every carrier; a player
    /// reports their level. The console is not a player level, so treat anything at or above
    /// <see cref="CommandPermission.Host"/> as trusted without a player behind it.
    /// </remarks>
    CommandPermission PermissionLevel { get; }

    /// <summary>Whether the sender may run the command named <paramref name="name"/>.</summary>
    /// <param name="name">The bare command name, e.g. <c>probe-admin</c>.</param>
    /// <remarks>
    /// The answer follows the level of the registered command: an unknown name falls back to the
    /// engine default, where operators and the console pass and an ordinary player is refused.
    /// </remarks>
    bool HasPermission(string name);
}
