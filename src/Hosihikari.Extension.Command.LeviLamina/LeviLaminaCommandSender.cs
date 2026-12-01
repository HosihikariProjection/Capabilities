using Hosihikari.Extension.Abstractions;
using InteropCommandOrigin = Hosihikari.Binding.LeviLamina.Interop.CommandOrigin;

namespace Hosihikari.Extension.Command.LeviLamina;

/// <summary>A command sender as the carrier reports it, valid only during the call.</summary>
/// <remarks>
/// The name comes straight off the origin. <see cref="Player"/> is null for now: the origin
/// exposes its entity as an <c>Actor</c> and the surface has no actor-to-player cast, so a player
/// object cannot be produced without one.
/// </remarks>
internal sealed class LeviLaminaCommandSender(InteropCommandOrigin origin) : ICommandSender
{
    public string Name { get; } = origin.getName();

    public IPlayerView? Player => null;
}
