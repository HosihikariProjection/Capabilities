namespace Hosihikari.Extension.Event;

/// <summary>A plugin was disabled.</summary>
/// <remarks>
/// Observation-only. Endstone publishes this from its native <c>PluginDisableEvent</c> through
/// the plugin loader after the plugin is marked disabled; LeviLamina and the self-hosted Bedrock
/// carrier do not publish it yet.
/// </remarks>
public sealed class PluginDisableEvent : ExtensionEvent
{
    /// <summary>Creates the event for the plugin that was disabled.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="pluginName"/> is <see langword="null"/>.
    /// </exception>
    public PluginDisableEvent(string pluginName)
    {
        PluginName = pluginName ?? throw new ArgumentNullException(nameof(pluginName));
    }

    /// <summary>The name of the plugin that was disabled.</summary>
    public string PluginName { get; }
}
