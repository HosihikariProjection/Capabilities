using Hosihikari.Extension.Abstractions;
using InteropPlayer = Hosihikari.Binding.LeviLamina.Interop.Player;
using InteropServerPlayer = Hosihikari.Binding.LeviLamina.Interop.ServerPlayer;

namespace Hosihikari.Carrier.LeviLamina;

/// <summary>A player as the carrier sees it, valid only during the callback that produced it.</summary>
/// <remarks>
/// Two native shapes reach this view and the C# wrappers share no base, so the projection is
/// resolved here rather than at each call site: an event hands over a borrowed <c>ServerPlayer</c>
/// and needs it back through <see cref="NativeView"/>; a command origin hands over a
/// <c>Player</c> already. <c>getNameTag()</c> sits on <c>Actor</c> and is not exported, so the
/// name comes from the Player-level equivalent, which is.
/// </remarks>
public sealed class LeviLaminaPlayerView : IPlayerView
{
    private readonly object _native;
    private readonly InteropPlayer? _player;

    public LeviLaminaPlayerView(InteropServerPlayer player)
        : this(player, player.AsPlayer())
    {
    }

    public LeviLaminaPlayerView(InteropPlayer player)
        : this(player, player)
    {
    }

    private LeviLaminaPlayerView(object native, InteropPlayer? player)
    {
        _native = native;
        _player = player;
        // Resolved once: these are shim calls, the view is read more than once per dispatch,
        // and the borrowed native object is only valid for the callback that produced it.
        Name = player?.getRealName() ?? "";
        // getXuid() is a pure virtual with no exported symbol; `_getXuid` is the virtual mirror the
        // surface emits for it (the `$` spelling, made identifier-safe).
        Xuid = player?._getXuid() ?? "";
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public string Xuid { get; }

    /// <inheritdoc/>
    public object NativeView => _native;

    /// <inheritdoc/>
    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (_player is null)
        {
            throw new InvalidOperationException(
                "The player view has no native player to send a message to."
            );
        }

        _player.sendMessage(message);
    }
}
