namespace Hosihikari.Extension.Event;

/// <summary>A location snapshot: a world (dimension) name, position and rotation.</summary>
/// <remarks>
/// A read-only value copied out of a carrier event. Coordinates are in blocks; yaw and pitch are
/// in degrees. When a handler writes a replacement location back to a carrier event, the world
/// name is informational and the carrier keeps its current dimension, while the position and
/// rotation are applied.
/// </remarks>
public sealed class PlayerLocation
{
    /// <summary>Creates a location snapshot.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="world"/> is <see langword="null"/>.</exception>
    public PlayerLocation(
        string world,
        float x,
        float y,
        float z,
        float yaw = 0.0f,
        float pitch = 0.0f
    )
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        Yaw = yaw;
        Pitch = pitch;
    }

    /// <summary>The world (dimension) name the location belongs to.</summary>
    public string World { get; }

    /// <summary>The x coordinate.</summary>
    public float X { get; }

    /// <summary>The y coordinate.</summary>
    public float Y { get; }

    /// <summary>The z coordinate.</summary>
    public float Z { get; }

    /// <summary>The yaw in degrees.</summary>
    public float Yaw { get; }

    /// <summary>The pitch in degrees.</summary>
    public float Pitch { get; }
}
