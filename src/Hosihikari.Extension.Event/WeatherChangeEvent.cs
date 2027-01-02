namespace Hosihikari.Extension.Event;

/// <summary>The rain state in a world is changing.</summary>
/// <remarks>
/// <para>
/// Endstone publishes this from its native <c>WeatherChangeEvent</c>; cancelling asks the carrier
/// to keep the current weather state. <see cref="ToWeatherState"/> is the target state reported
/// by the carrier and is read-only. LeviLamina's entity bridge (version 4) and the self-hosted
/// Bedrock carrier's event bridge (version 10) publish it from their weather-change records and
/// write cancellation back; the native hooks are pending in the shim.
/// </para>
/// </remarks>
public sealed class WeatherChangeEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the weather change.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="world"/> is <see langword="null"/>.</exception>
    public WeatherChangeEvent(string world, bool toWeatherState)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        ToWeatherState = toWeatherState;
    }

    /// <summary>The world (dimension) name whose weather is changing.</summary>
    public string World { get; }

    /// <summary>Whether the weather is being changed to raining.</summary>
    public bool ToWeatherState { get; }
}
