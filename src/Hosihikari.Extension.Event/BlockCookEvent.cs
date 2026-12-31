namespace Hosihikari.Extension.Event;

/// <summary>A campfire finished cooking an item.</summary>
/// <remarks>
/// <para>
/// The contract describes the campfire block: <see cref="World"/>, <see cref="X"/> /
/// <see cref="Y"/> / <see cref="Z"/>, <see cref="BlockType"/> and the sorted
/// <see cref="BlockStates"/> map plus its JSON form, together with the consumed source item and
/// the produced result item snapshots. Endstone builds this from its <c>BlockCookEvent</c>, which
/// fires only for campfires and soul campfires.
/// </para>
/// <para>
/// Cancelling asks the carrier not to spawn the result and leaves the source item cooking in the
/// campfire, so the cook may retry. The result item is read-only in this batch; rewriting it
/// through the native <c>setResult</c> is not part of the contract yet.
/// </para>
/// </remarks>
public sealed class BlockCookEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for a campfire cook.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="world"/>, <paramref name="blockType"/>, <paramref name="sourceItemType"/>
    /// or <paramref name="resultItemType"/> is <see langword="null"/>.
    /// </exception>
    public BlockCookEvent(
        string world,
        int x,
        int y,
        int z,
        string blockType,
        IReadOnlyDictionary<string, object>? blockStates = null,
        string sourceItemType = "",
        int sourceAmount = 0,
        string resultItemType = "",
        int resultAmount = 0
    )
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        BlockType = blockType ?? throw new ArgumentNullException(nameof(blockType));
        BlockStates = BlockEventStates.Copy(blockStates);
        BlockStatesJson = BlockEventStates.ToJson(BlockStates);
        SourceItemType =
            sourceItemType ?? throw new ArgumentNullException(nameof(sourceItemType));
        SourceAmount = sourceAmount;
        ResultItemType =
            resultItemType ?? throw new ArgumentNullException(nameof(resultItemType));
        ResultAmount = resultAmount;
    }

    /// <summary>The world (dimension) name the campfire is in.</summary>
    public string World { get; }

    /// <summary>The campfire's x coordinate.</summary>
    public int X { get; }

    /// <summary>The campfire's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The campfire's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The campfire block identifier, for example <c>minecraft:campfire</c>.</summary>
    public string BlockType { get; }

    /// <summary>The campfire block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }

    /// <summary>
    /// The source item's identifier, for example <c>minecraft:beef</c>; empty when the carrier
    /// did not report one.
    /// </summary>
    public string SourceItemType { get; }

    /// <summary>The source stack amount.</summary>
    public int SourceAmount { get; }

    /// <summary>
    /// The result item's identifier, for example <c>minecraft:cooked_beef</c>; empty when the
    /// carrier did not report one.
    /// </summary>
    public string ResultItemType { get; }

    /// <summary>The result stack amount.</summary>
    public int ResultAmount { get; }
}
