using Hosihikari.Extension.Abstractions;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>A player as the event callback hands it over, valid only during the callback.</summary>
internal sealed class BedrockPlayerView : IPlayerView
{
    private readonly InteropPlayer? _player;

    internal BedrockPlayerView(BedrockEvent source)
        : this(
            (source ?? throw new ArgumentNullException(nameof(source))).Player,
            source.Name,
            source.Xuid
        ) { }

    internal BedrockPlayerView(nint player, string name, string xuid)
    {
        Name = name;
        Xuid = xuid;
        _player = player == 0 ? null : InteropPlayer.Borrow(player);
    }

    public string Name { get; }

    public string Xuid { get; }

    public object? NativeView => _player;

    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (_player is null)
        {
            throw new InvalidOperationException(
                "The player view has no native player to send a message to."
            );
        }

        _player.displayClientMessage(message);
    }
}
