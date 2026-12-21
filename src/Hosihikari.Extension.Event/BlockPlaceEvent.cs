using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player placed a block.</summary>
/// <remarks>
/// The block snapshot describes the block placed into the world. When the carrier reports them,
/// <see cref="ReplacedBlock"/> describes the block that was replaced at the placed position and
/// <see cref="AgainstBlock"/> the block the new block was placed against. The held item (the item
/// being placed) is reported through <see cref="HasItem"/> and <see cref="ItemType"/> when the
/// carrier can read it. Cancelling the event asks the carrier not to place the block.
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
        IReadOnlyDictionary<string, object>? blockStates = null,
        bool hasItem = false,
        string? itemType = null,
        BlockSnapshot? replacedBlock = null,
        BlockSnapshot? againstBlock = null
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
        HasItem = hasItem;
        ItemType = hasItem ? itemType ?? string.Empty : string.Empty;
        ReplacedBlock = replacedBlock;
        AgainstBlock = againstBlock;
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

    /// <summary>Whether the player held an item at the time of the placement.</summary>
    public bool HasItem { get; }

    /// <summary>
    /// The held item's identifier, for example <c>minecraft:oak_log</c>; empty when the player
    /// held no item or the carrier did not report one.
    /// </summary>
    public string ItemType { get; }

    /// <summary>
    /// The block that was replaced at the placed position, or <see langword="null"/> when the
    /// carrier did not report it (or it reported no block there).
    /// </summary>
    public BlockSnapshot? ReplacedBlock { get; }

    /// <summary>
    /// The block the new block was placed against, or <see langword="null"/> when the carrier did
    /// not report it.
    /// </summary>
    public BlockSnapshot? AgainstBlock { get; }
}
