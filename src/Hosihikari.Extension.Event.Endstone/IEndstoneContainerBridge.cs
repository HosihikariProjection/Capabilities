namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The shim's container transaction exports, behind an interface so tests can fake them.</summary>
internal interface IEndstoneContainerBridge
{
    /// <summary>
    /// Installs the container hook and hands each completed transaction to the sink. When
    /// <paramref name="changing"/> is supplied, the shim also hands it every transaction before
    /// execution so it can veto the transaction or rewrite moved quantities in place.
    /// </summary>
    int Attach(
        Action<EndstoneContainerRecord> sink,
        Action<EndstoneContainerTransactionRecord>? changing = null
    );

    /// <summary>Removes the container hook and waits for in-flight callbacks to drain.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}

/// <summary>One container-side stack change decoded from the shim's event record.</summary>
/// <remarks>
/// The values mirror <c>HosihikariContainerEvent</c> in the Endstone shim's
/// <c>container_bridge.h</c>; strings are copied out of the borrowed native views.
/// </remarks>
internal sealed class EndstoneContainerRecord
{
    /// <summary>The Bedrock <c>Player*</c>, borrowed for the callback only.</summary>
    public nint Player { get; init; }

    /// <summary>The player's name at the time of the transaction.</summary>
    public string PlayerName { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, possibly empty.</summary>
    public string PlayerXuid { get; init; } = string.Empty;

    /// <summary>The dimension name, possibly empty.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The moved stack's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; init; } = string.Empty;

    /// <summary>The Bedrock container id of the container side.</summary>
    public int ContainerId { get; init; }

    /// <summary>The legacy container type value, or -1 when unreadable.</summary>
    public int ContainerType { get; init; }

    /// <summary>The container block's x coordinate when <see cref="HasBlock"/> is true.</summary>
    public int X { get; init; }

    /// <summary>The container block's y coordinate when <see cref="HasBlock"/> is true.</summary>
    public int Y { get; init; }

    /// <summary>The container block's z coordinate when <see cref="HasBlock"/> is true.</summary>
    public int Z { get; init; }

    /// <summary>Whether the coordinates came from the open block container.</summary>
    public bool HasBlock { get; init; }

    /// <summary>The number of items the stack changed by.</summary>
    public int Amount { get; init; }

    /// <summary>0 for a stack entering the container, 1 for a stack leaving it.</summary>
    public int Action { get; init; }

    /// <summary>The container-side slot index, or -1 when the shim did not report one.</summary>
    public int Slot { get; init; } = -1;

    /// <summary>
    /// The paired player-inventory slot index, or -1 when the shim could not pair one uniquely.
    /// </summary>
    public int PlayerSlot { get; init; } = -1;

    /// <summary>The moved stack's metadata snapshot, or empty when the record did not carry one.</summary>
    public ItemMetaSnapshot Meta { get; init; } = ItemMetaSnapshot.Empty;
}

/// <summary>One pre-execution container-side stack change decoded from the shim's record.</summary>
internal sealed class EndstoneContainerChangeRecord
{
    /// <summary>The container-side slot index, or -1 when the shim did not report one.</summary>
    public int Slot { get; init; } = -1;

    /// <summary>
    /// The paired player-inventory slot index, or -1 when the shim could not pair one uniquely.
    /// </summary>
    public int PlayerSlot { get; init; } = -1;

    /// <summary>The moved stack's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; init; } = string.Empty;

    /// <summary>The number of items the transaction would move.</summary>
    public int Amount { get; init; }

    /// <summary>0 for a stack entering the container, 1 for a stack leaving it.</summary>
    public int Action { get; init; }

    /// <summary>The moved stack's metadata snapshot, or empty when the record did not carry one.</summary>
    public ItemMetaSnapshot Meta { get; init; } = ItemMetaSnapshot.Empty;

    /// <summary>
    /// The quantity written back to the shim; starts as <see cref="Amount"/> and may be replaced
    /// by the changing sink before the callback returns.
    /// </summary>
    public int WriteAmount { get; set; }
}

/// <summary>One transaction before execution decoded from the shim's version 4 record.</summary>
internal sealed class EndstoneContainerTransactionRecord
{
    /// <summary>The Bedrock <c>Player*</c>, borrowed for the callback only.</summary>
    public nint Player { get; init; }

    /// <summary>The player's name at the time of the transaction.</summary>
    public string PlayerName { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, possibly empty.</summary>
    public string PlayerXuid { get; init; } = string.Empty;

    /// <summary>The dimension name, possibly empty.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The Bedrock container id of the open container side.</summary>
    public int ContainerId { get; init; }

    /// <summary>The legacy container type value, or -1 when unreadable.</summary>
    public int ContainerType { get; init; } = -1;

    /// <summary>The container block's x coordinate when <see cref="HasBlock"/> is true.</summary>
    public int X { get; init; }

    /// <summary>The container block's y coordinate when <see cref="HasBlock"/> is true.</summary>
    public int Y { get; init; }

    /// <summary>The container block's z coordinate when <see cref="HasBlock"/> is true.</summary>
    public int Z { get; init; }

    /// <summary>Whether the coordinates came from the open block container.</summary>
    public bool HasBlock { get; init; }

    /// <summary>The transaction's container-side changes in shim order.</summary>
    public IReadOnlyList<EndstoneContainerChangeRecord> Changes { get; init; } = [];

    /// <summary>Whether the changing sink asked to reject the whole transaction.</summary>
    public bool Cancel { get; set; }
}
