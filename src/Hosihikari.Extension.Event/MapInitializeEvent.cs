namespace Hosihikari.Extension.Event;

/// <summary>A map was initialized.</summary>
/// <remarks>
/// <para>
/// Observation-only. The contract mirrors the carrier's map view: its unique id, world
/// (dimension) name, scale, center coordinates, lock state, unlimited-tracking flag and whether
/// the map is virtual. Endstone publishes this from its native <c>MapInitializeEvent</c>;
/// LeviLamina and the self-hosted Bedrock carrier do not publish it yet.
/// </para>
/// </remarks>
public sealed class MapInitializeEvent : ExtensionEvent
{
    /// <summary>Creates the event for the initialized map.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="world"/> is <see langword="null"/>.</exception>
    public MapInitializeEvent(
        long mapId,
        string world,
        int scale,
        int centerX,
        int centerZ,
        bool locked,
        bool unlimitedTracking,
        bool isVirtual
    )
    {
        MapId = mapId;
        World = world ?? throw new ArgumentNullException(nameof(world));
        Scale = scale;
        CenterX = centerX;
        CenterZ = centerZ;
        Locked = locked;
        UnlimitedTracking = unlimitedTracking;
        IsVirtual = isVirtual;
    }

    /// <summary>The unique map id.</summary>
    public long MapId { get; }

    /// <summary>The world (dimension) name the map belongs to.</summary>
    public string World { get; }

    /// <summary>The map scale.</summary>
    public int Scale { get; }

    /// <summary>The map's center x coordinate.</summary>
    public int CenterX { get; }

    /// <summary>The map's center z coordinate.</summary>
    public int CenterZ { get; }

    /// <summary>Whether the map is locked.</summary>
    public bool Locked { get; }

    /// <summary>Whether unlimited tracking is enabled.</summary>
    public bool UnlimitedTracking { get; }

    /// <summary>Whether the map is virtual (its lowermost renderer is plugin-provided).</summary>
    public bool IsVirtual { get; }
}
