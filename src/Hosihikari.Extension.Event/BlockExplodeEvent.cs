namespace Hosihikari.Extension.Event;

/// <summary>A block is exploding without an exploding entity, for example a bed in the Nether.</summary>
/// <remarks>
/// <para>
/// The contract describes the block at the explosion position: <see cref="World"/>,
/// <see cref="X"/> / <see cref="Y"/> / <see cref="Z"/>, <see cref="BlockType"/> and the sorted
/// <see cref="BlockStates"/> map plus its JSON form. Endstone builds this from its
/// <c>BlockExplodeEvent</c> block at the last explosion position; LeviLamina and the self-hosted
/// Bedrock carrier read the block at the position passed to their explosion entry point. When a
/// carrier cannot read the block, the block type and states are empty and the coordinates are
/// normalized to zero.
/// </para>
/// <para>
/// Cancelling asks the carrier not to explode the block. The affected block list is not part of
/// the contract in this batch.
/// </para>
/// </remarks>
public sealed class BlockExplodeEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the exploding block.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="world"/> or <paramref name="blockType"/> is <see langword="null"/>.
    /// </exception>
    public BlockExplodeEvent(
        string world,
        int x,
        int y,
        int z,
        string blockType,
        IReadOnlyDictionary<string, object>? blockStates = null
    )
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        BlockType = blockType ?? throw new ArgumentNullException(nameof(blockType));
        BlockStates = BlockEventStates.Copy(blockStates);
        BlockStatesJson = BlockEventStates.ToJson(BlockStates);
    }

    /// <summary>The world (dimension) name the block is exploding in.</summary>
    public string World { get; }

    /// <summary>The exploding block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The exploding block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The exploding block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The exploding block's identifier, for example <c>minecraft:bed</c>.</summary>
    public string BlockType { get; }

    /// <summary>The exploding block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }
}
