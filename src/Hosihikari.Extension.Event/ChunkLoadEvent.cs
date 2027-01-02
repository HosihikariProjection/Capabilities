namespace Hosihikari.Extension.Event;

/// <summary>A chunk was loaded.</summary>
/// <remarks>
/// <para>
/// Observation-only. The contract describes the chunk by its world (dimension) name and chunk
/// coordinates. Endstone publishes this from its native <c>ChunkLoadEvent</c>; LeviLamina's
/// managed entity bridge (version 4) and the self-hosted Bedrock carrier's event bridge
/// (version 10) publish it from their chunk-load records when the shim reports them (the native
/// hooks are pending in the shim).
/// </para>
/// </remarks>
public sealed class ChunkLoadEvent : ExtensionEvent
{
    /// <summary>Creates the event for the loaded chunk.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="world"/> is <see langword="null"/>.</exception>
    public ChunkLoadEvent(string world, int chunkX, int chunkZ)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        ChunkX = chunkX;
        ChunkZ = chunkZ;
    }

    /// <summary>The world (dimension) name the chunk belongs to.</summary>
    public string World { get; }

    /// <summary>The chunk's x coordinate.</summary>
    public int ChunkX { get; }

    /// <summary>The chunk's z coordinate.</summary>
    public int ChunkZ { get; }
}
