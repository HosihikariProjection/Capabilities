using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player broke a block.</summary>
/// <remarks>
/// The block snapshot describes the block as it was before the break. Cancelling the event asks
/// the carrier not to break the block and not to drop experience.
/// </remarks>
public sealed class BlockBreakEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the block that is about to be broken.</summary>
    public BlockBreakEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string blockType,
        IReadOnlyDictionary<string, object>? blockStates = null
    )
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        BlockType = blockType ?? throw new ArgumentNullException(nameof(blockType));
        BlockStates = BlockEventStates.Copy(blockStates);
        BlockStatesJson = BlockEventStates.ToJson(BlockStates);
    }

    /// <summary>The player that broke the block.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the block was in.</summary>
    public string World { get; }

    /// <summary>The block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The broken block's identifier, for example <c>minecraft:stone</c>.</summary>
    public string BlockType { get; }

    /// <summary>The broken block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }
}
