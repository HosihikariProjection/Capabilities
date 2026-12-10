using Hosihikari.Binding.Endstone;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Command.Endstone;

/// <summary>A command sender as the carrier reports it, valid only during the call.</summary>
/// <remarks>
/// The console and the <c>execute as</c> origins keep <see cref="Player"/> null; the console
/// reports itself as <c>Server</c>. The player is resolved once, because the native sender is
/// only valid for the call.
/// </remarks>
internal sealed class EndstoneCommandSender(string name, IPlayerView? player) : ICommandSender
{
    public string Name { get; } = name;

    public IPlayerView? Player { get; } = player;
}

/// <summary>A player behind a command sender.</summary>
internal sealed class EndstonePlayerView(Player player) : IPlayerView
{
    public string Name => player.Name;

    public string Xuid => player.Xuid;

    public object? NativeView => player;
}
