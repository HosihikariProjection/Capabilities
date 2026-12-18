using Hosihikari.Extension.Abstractions;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;

namespace Hosihikari.Extension.Command.Bedrock;

/// <summary>A player as an origin hands it over, valid only during the call.</summary>
/// <remarks>
/// The name comes off the actor (<c>getRealName</c> is not projected on the 1.21.3 surface), the
/// xuid off the resolved player. Resolved once: these are shim calls and the borrowed objects are
/// only valid for the callback.
/// </remarks>
internal sealed class BedrockPlayerView(InteropPlayer player, string name) : IPlayerView
{
    public string Name { get; } = name;

    public string Xuid { get; } = player.getXuid();

    public object NativeView => player;

    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        player.displayClientMessage(message);
    }
}
