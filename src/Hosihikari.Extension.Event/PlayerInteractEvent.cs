using System.Numerics;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player interacted with a block or the air.</summary>
/// <remarks>
/// Block interactions carry the clicked block's snapshot (world, coordinates, type and sorted
/// state map + JSON), the clicked face and, when the carrier reports one, the block-local click
/// point on that face. Air interactions carry no block: <see cref="HasBlock"/> is
/// <see langword="false"/>, the coordinates are zero, <see cref="BlockType"/> is empty, the
/// states are empty, <see cref="Face"/> is <see cref="BlockFace.Unknown"/> and
/// <see cref="ClickedPosition"/> is <see langword="null"/>. Both shapes also carry the held item
/// through <see cref="HasItem"/> and <see cref="ItemType"/>. Cancelling the event asks the carrier
/// not to perform the interaction (for example, not to break or use the clicked block).
/// </remarks>
public sealed class PlayerInteractEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for an interaction with a block.</summary>
    public PlayerInteractEvent(
        IPlayerView player,
        PlayerInteractAction action,
        string world,
        int x,
        int y,
        int z,
        string blockType,
        IReadOnlyDictionary<string, object>? blockStates = null
    )
        : this(
            player,
            action,
            world,
            x,
            y,
            z,
            blockType,
            blockStates,
            BlockFace.Unknown,
            null
        ) { }

    /// <summary>
    /// Creates the event for an interaction with a block, including its face, click point and held
    /// item.
    /// </summary>
    public PlayerInteractEvent(
        IPlayerView player,
        PlayerInteractAction action,
        string world,
        int x,
        int y,
        int z,
        string blockType,
        IReadOnlyDictionary<string, object>? blockStates,
        BlockFace face,
        Vector3? clickedPosition,
        bool hasItem = false,
        string? itemType = null
    )
    {
        ValidateAction(action);
        ValidateFace(face);
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Action = action;
        HasBlock = true;
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        BlockType = blockType ?? throw new ArgumentNullException(nameof(blockType));
        BlockStates = BlockEventStates.Copy(blockStates);
        BlockStatesJson = BlockEventStates.ToJson(BlockStates);
        Face = face;
        ClickedPosition = clickedPosition;
        HasItem = hasItem;
        ItemType = hasItem ? itemType ?? string.Empty : string.Empty;
    }

    /// <summary>Creates the event for an interaction with the air.</summary>
    public PlayerInteractEvent(
        IPlayerView player,
        PlayerInteractAction action,
        string world,
        bool hasItem = false,
        string? itemType = null
    )
    {
        ValidateAction(action);
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Action = action;
        HasBlock = false;
        World = world ?? throw new ArgumentNullException(nameof(world));
        BlockType = string.Empty;
        BlockStates = BlockEventStates.Empty;
        Face = BlockFace.Unknown;
        HasItem = hasItem;
        ItemType = hasItem ? itemType ?? string.Empty : string.Empty;
    }

    /// <summary>The player that interacted.</summary>
    public IPlayerView Player { get; }

    /// <summary>Which click triggered the interaction.</summary>
    public PlayerInteractAction Action { get; }

    /// <summary>Whether the interaction involved a block.</summary>
    public bool HasBlock { get; }

    /// <summary>The world (dimension) name the interaction happened in.</summary>
    public string World { get; }

    /// <summary>The clicked block's x coordinate, or zero for an air interaction.</summary>
    public int X { get; }

    /// <summary>The clicked block's y coordinate, or zero for an air interaction.</summary>
    public int Y { get; }

    /// <summary>The clicked block's z coordinate, or zero for an air interaction.</summary>
    public int Z { get; }

    /// <summary>
    /// The clicked block's identifier, for example <c>minecraft:stone</c>; empty for an air
    /// interaction.
    /// </summary>
    public string BlockType { get; }

    /// <summary>The clicked block's states, sorted by key; empty for an air interaction.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }

    /// <summary>
    /// The clicked block's face, or <see cref="BlockFace.Unknown"/> for an air interaction or
    /// when the carrier did not report one.
    /// </summary>
    public BlockFace Face { get; }

    /// <summary>
    /// The clicked point on the block, relative to the block corner (each component between 0
    /// and 1 inclusive), or <see langword="null"/> when the carrier did not report one (only
    /// some right-click-block interactions carry it).
    /// </summary>
    public Vector3? ClickedPosition { get; }

    /// <summary>Whether the player held an item at the time of the interaction.</summary>
    public bool HasItem { get; }

    /// <summary>
    /// The held item's identifier, for example <c>minecraft:stone</c>; empty when the player held
    /// no item or the carrier did not report one.
    /// </summary>
    public string ItemType { get; }

    private static void ValidateAction(PlayerInteractAction action)
    {
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown interaction action.");
        }
    }

    private static void ValidateFace(BlockFace face)
    {
        if (!Enum.IsDefined(face))
        {
            throw new ArgumentOutOfRangeException(nameof(face), face, "Unknown block face.");
        }
    }
}
