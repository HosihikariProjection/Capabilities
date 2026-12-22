namespace Hosihikari.Extension.Event;

/// <summary>An immutable snapshot of a block adjacent to a block event.</summary>
/// <remarks>
/// Carries the block's coordinates, identifier and sorted state map + JSON. The state map is
/// copied when the snapshot is created, so later changes to the source do not alter it.
/// </remarks>
public sealed class BlockSnapshot
{
    /// <summary>Creates a snapshot of a block.</summary>
    public BlockSnapshot(
        int x,
        int y,
        int z,
        string blockType,
        IReadOnlyDictionary<string, object>? blockStates = null
    )
    {
        X = x;
        Y = y;
        Z = z;
        BlockType = blockType ?? throw new ArgumentNullException(nameof(blockType));
        BlockStates = BlockEventStates.Copy(blockStates);
        BlockStatesJson = BlockEventStates.ToJson(BlockStates);
    }

    /// <summary>The block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The block's identifier, for example <c>minecraft:stone</c>.</summary>
    public string BlockType { get; }

    /// <summary>The block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }
}
