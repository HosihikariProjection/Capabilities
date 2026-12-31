namespace Hosihikari.Extension.Event;

/// <summary>Why the server completed a load.</summary>
/// <remarks>
/// The values match Endstone's <c>ServerLoadEvent::LoadType</c> one to one. A carrier that only
/// reports one lifecycle point publishes that member and leaves the other unused.
/// </remarks>
public enum ServerLoadType
{
    /// <summary>The initial server startup completed.</summary>
    Startup = 0,

    /// <summary>A server reload completed.</summary>
    Reload = 1,
}
