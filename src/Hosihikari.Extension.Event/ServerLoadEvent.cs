namespace Hosihikari.Extension.Event;

/// <summary>The server finished starting up or reloading.</summary>
/// <remarks>
/// <para>
/// Observation-only. Endstone publishes this from its native <c>ServerLoadEvent</c> for both
/// startup and reload. LeviLamina maps the loader's <c>ServerStartedEvent</c> to
/// <see cref="ServerLoadType.Startup"/> only, because the loader exposes no reload event; it
/// publishes on the first level tick after that event because the loader raises it before any
/// mod is enabled. The self-hosted Bedrock carrier publishes <see cref="ServerLoadType.Startup"/>
/// once from an event bridge version 10 record after startup completes; it has no reload hook,
/// and the native hook is pending in the shim.
/// </para>
/// </remarks>
public sealed class ServerLoadEvent : ExtensionEvent
{
    /// <summary>Creates the event for the completed load.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="loadType"/> is not a <see cref="ServerLoadType"/> value.
    /// </exception>
    public ServerLoadEvent(ServerLoadType loadType)
    {
        if (!Enum.IsDefined(loadType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(loadType),
                loadType,
                "Unknown server load type."
            );
        }

        LoadType = loadType;
    }

    /// <summary>Whether startup or a reload completed.</summary>
    public ServerLoadType LoadType { get; }
}
