using Hosihikari.Carrier.LeviLamina;
using Hosihikari.Extension.Abstractions;
using InteropCommandOrigin = Hosihikari.Binding.LeviLamina.Interop.CommandOrigin;

namespace Hosihikari.Extension.Command.LeviLamina;

/// <summary>A command sender as the carrier reports it, valid only during the call.</summary>
/// <remarks>
/// The name comes straight off the origin. Console, command-block and wrapper origins carry no
/// entity, so <see cref="Player"/> stays null and <see cref="IsActor"/> is false for them; an
/// actor origin carries one, and <c>TryAsPlayer</c> yields null rather than a wrong object for a
/// non-player entity. Resolved once — an origin is only valid for the call, and the context may
/// read the sender more than once.
/// </remarks>
internal sealed class LeviLaminaCommandSender(
    InteropCommandOrigin origin,
    Func<string, CommandPermission?> levelOf
) : ICommandSender
{
    public string Name { get; } = origin.getName();

    public IPlayerView? Player { get; } = ResolvePlayer(origin);

    public bool IsActor { get; } = origin.getEntity() is not null;

    public CommandPermission PermissionLevel { get; } = (CommandPermission)origin.getPermissionsLevel();

    public bool HasPermission(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        // An unknown name is the unregistered-node default: operators pass, players are refused.
        return PermissionLevel >= (levelOf(name) ?? CommandPermission.Admin);
    }

    private static IPlayerView? ResolvePlayer(InteropCommandOrigin origin) =>
        origin.getEntity()?.TryAsPlayer() is { } player ? new LeviLaminaPlayerView(player) : null;
}
