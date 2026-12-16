using Hosihikari.Extension.Abstractions;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>A player as the event callback hands it over, valid only during the callback.</summary>
internal sealed class BedrockPlayerView : IPlayerView
{
    internal BedrockPlayerView(BedrockEvent source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Name = source.Name;
        Xuid = source.Xuid;
        NativeView = source.Player == 0 ? null : InteropPlayer.Borrow(source.Player);
    }

    public string Name { get; }

    public string Xuid { get; }

    public object? NativeView { get; }
}
