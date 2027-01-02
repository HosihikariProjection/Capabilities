namespace Hosihikari.Extension.Event;

/// <summary>The thunder state in a world is changing.</summary>
/// <remarks>
/// <para>
/// Endstone publishes this from its native <c>ThunderChangeEvent</c>; cancelling asks the carrier
/// to keep the current thunder state. <see cref="ToThunderState"/> is the target state reported
/// by the carrier and is read-only. LeviLamina's entity bridge (version 4) and the self-hosted
/// Bedrock carrier's event bridge (version 10) publish it from their thunder-change records and
/// write cancellation back; the native hooks are pending in the shim.
/// </para>
/// </remarks>
public sealed class ThunderChangeEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the thunder change.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="world"/> is <see langword="null"/>.</exception>
    public ThunderChangeEvent(string world, bool toThunderState)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        ToThunderState = toThunderState;
    }

    /// <summary>The world (dimension) name whose thunder state is changing.</summary>
    public string World { get; }

    /// <summary>Whether thunder is being changed to thundering.</summary>
    public bool ToThunderState { get; }
}
