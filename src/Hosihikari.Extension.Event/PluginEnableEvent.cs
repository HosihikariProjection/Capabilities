namespace Hosihikari.Extension.Event;

/// <summary>A plugin was enabled.</summary>
/// <remarks>
/// Observation-only. Endstone publishes this from its native <c>PluginEnableEvent</c> through
/// the plugin loader after the plugin is marked enabled; LeviLamina and the self-hosted Bedrock
/// carrier do not publish it yet. Plugins enabled before the listener is registered are not
/// observed.
/// </remarks>
public sealed class PluginEnableEvent : ExtensionEvent
{
    /// <summary>Creates the event for the plugin that was enabled.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="pluginName"/> is <see langword="null"/>.
    /// </exception>
    public PluginEnableEvent(string pluginName)
    {
        PluginName = pluginName ?? throw new ArgumentNullException(nameof(pluginName));
    }

    /// <summary>The name of the plugin that was enabled.</summary>
    public string PluginName { get; }
}
