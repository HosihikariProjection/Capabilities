using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Command.Bedrock;

/// <summary>A command sender as the engine reports it, valid only during the call.</summary>
/// <remarks>
/// The console origin and other entity-less origins keep <see cref="Player"/> null; the console
/// reports itself as <c>Server</c>. The player is resolved once, because the origin is only valid
/// for the call.
/// </remarks>
internal sealed class BedrockCommandSender(string name, IPlayerView? player) : ICommandSender
{
    public string Name { get; } = name;

    public IPlayerView? Player { get; } = player;
}
