namespace Hosihikari.Extension.Event;

/// <summary>A piston is about to retract.</summary>
/// <remarks>
/// <para>
/// The contract describes the piston block: <see cref="World"/>, <see cref="X"/> / <see cref="Y"/>
/// / <see cref="Z"/>, <see cref="BlockType"/> and the sorted <see cref="BlockStates"/> map plus
/// its JSON form. <see cref="Direction"/> is the direction the piston head retracts toward, which
/// is opposite to the piston's facing direction. Endstone builds this from its
/// <c>BlockPistonRetractEvent</c>.
/// </para>
/// <para>
/// Cancelling asks the carrier to skip this retraction. The affected blocks and attached blocks
/// are not part of the contract in this batch, and LeviLamina and the self-hosted Bedrock carrier
/// do not publish this event yet.
/// </para>
/// </remarks>
public sealed class BlockPistonRetractEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for a piston that is about to retract.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="world"/> or <paramref name="blockType"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="direction"/> is not a <see cref="BlockFace"/> value.
    /// </exception>
    public BlockPistonRetractEvent(
        string world,
        int x,
        int y,
        int z,
        string blockType,
        BlockFace direction,
        IReadOnlyDictionary<string, object>? blockStates = null
    )
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        BlockType = blockType ?? throw new ArgumentNullException(nameof(blockType));
        ValidateDirection(direction);
        Direction = direction;
        BlockStates = BlockEventStates.Copy(blockStates);
        BlockStatesJson = BlockEventStates.ToJson(BlockStates);
    }

    /// <summary>The world (dimension) name the piston is in.</summary>
    public string World { get; }

    /// <summary>The piston's x coordinate.</summary>
    public int X { get; }

    /// <summary>The piston's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The piston's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The piston block identifier, for example <c>minecraft:sticky_piston</c>.</summary>
    public string BlockType { get; }

    /// <summary>The piston block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }

    /// <summary>The retraction direction (opposite to the piston's facing direction).</summary>
    public BlockFace Direction { get; }

    private static void ValidateDirection(BlockFace direction)
    {
        if (!Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(
                nameof(direction),
                direction,
                "Unknown block face."
            );
        }
    }
}
