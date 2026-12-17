using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player placed a block.</summary>
/// <remarks>
/// The block snapshot describes the block placed into the world. Cancelling the event asks the
/// carrier not to place the block.
/// </remarks>
public sealed class BlockPlaceEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the block that is about to be placed.</summary>
    public BlockPlaceEvent(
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

    /// <summary>The player that placed the block.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the block was placed in.</summary>
    public string World { get; }

    /// <summary>The placed block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The placed block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The placed block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The placed block's identifier, for example <c>minecraft:stone</c>.</summary>
    public string BlockType { get; }

    /// <summary>The placed block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }
}
