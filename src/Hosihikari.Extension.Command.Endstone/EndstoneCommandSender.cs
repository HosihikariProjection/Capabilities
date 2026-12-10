using Hosihikari.Binding.Endstone;
using Hosihikari.Extension.Abstractions;
using InteropLevel = Hosihikari.Binding.Endstone.PermissionLevel;

namespace Hosihikari.Extension.Command.Endstone;

/// <summary>A command sender as the carrier reports it, valid only during the call.</summary>
/// <remarks>
/// The console and the <c>execute as</c> origins keep <see cref="Player"/> null; the console
/// reports itself as <c>Server</c>. The player is resolved once, because the native sender is
/// only valid for the call; the wrapper behind <see cref="PermissionLevel"/> and
/// <see cref="HasPermission"/> shares the same lifetime.
/// </remarks>
internal sealed class EndstoneCommandSender(CommandSender sender, IPlayerView? player) : ICommandSender
{
    public string Name { get; } = sender.Name;

    public IPlayerView? Player { get; } = player;

    // Endstone has three levels; the contract carries the engine's list. An operator is the
    // engine's admin level and the console sits above every player level.
    public CommandPermission PermissionLevel { get; } =
        sender.PermissionLevel switch
        {
            InteropLevel.Operator => CommandPermission.Admin,
            InteropLevel.Console => CommandPermission.Host,
            _ => CommandPermission.Any,
        };

    public bool HasPermission(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return sender.HasPermission(name);
    }
}

/// <summary>A player behind a command sender.</summary>
internal sealed class EndstonePlayerView(Player player) : IPlayerView
{
    public string Name => player.Name;

    public string Xuid => player.Xuid;

    public object? NativeView => player;
}
