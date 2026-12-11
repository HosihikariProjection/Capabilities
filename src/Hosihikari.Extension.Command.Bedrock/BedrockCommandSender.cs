using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Command.Bedrock;

/// <summary>A command sender as the engine reports it, valid only during the call.</summary>
/// <remarks>
/// The console origin and other entity-less origins keep <see cref="Player"/> null; only the
/// console also keeps <see cref="IsActor"/> false. The player and the level are resolved once,
/// because the origin is only valid for the call.
/// </remarks>
internal sealed class BedrockCommandSender(
    string name,
    IPlayerView? player,
    bool isActor,
    CommandPermission level,
    Func<string, CommandPermission?> levelOf
) : ICommandSender
{
    public string Name { get; } = name;

    public IPlayerView? Player { get; } = player;

    public bool IsActor { get; } = isActor;

    public CommandPermission PermissionLevel { get; } = level;

    public bool HasPermission(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        // An unknown name is the unregistered-node default: operators pass, players are refused.
        return PermissionLevel >= (levelOf(name) ?? CommandPermission.Admin);
    }
}
