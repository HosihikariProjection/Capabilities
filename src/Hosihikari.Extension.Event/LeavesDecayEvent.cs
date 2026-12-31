namespace Hosihikari.Extension.Event;

/// <summary>Leaves are about to decay naturally.</summary>
/// <remarks>
/// <para>
/// The contract describes the decaying leaves block: <see cref="World"/>, <see cref="X"/> /
/// <see cref="Y"/> / <see cref="Z"/>, <see cref="BlockType"/> and the sorted
/// <see cref="BlockStates"/> map plus its JSON form. Endstone builds this from its
/// <c>LeavesDecayEvent</c>, which fires during natural random-tick decay; persistent leaves do not
/// decay.
/// </para>
/// <para>
/// Cancelling keeps the leaves block and asks the carrier not to spawn its drops. LeviLamina and
/// the self-hosted Bedrock carrier do not publish this event yet.
/// </para>
/// </remarks>
public sealed class LeavesDecayEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for leaves that are about to decay.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="world"/> or <paramref name="blockType"/> is <see langword="null"/>.
    /// </exception>
    public LeavesDecayEvent(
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

    /// <summary>The world (dimension) name the leaves are in.</summary>
    public string World { get; }

    /// <summary>The leaves block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The leaves block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The leaves block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The leaves block identifier, for example <c>minecraft:oak_leaves</c>.</summary>
    public string BlockType { get; }

    /// <summary>The leaves block's states, sorted by key.</summary>
    public IReadOnlyDictionary<string, object> BlockStates { get; }

    /// <summary>The block states as a JSON object, or <see langword="null"/> when there are none.</summary>
    public string? BlockStatesJson { get; }
}
