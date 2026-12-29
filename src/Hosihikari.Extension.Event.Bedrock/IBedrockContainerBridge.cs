namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>One successful container-side stack change reported by the Bedrock shim.</summary>
internal sealed class BedrockContainerRecord
{
    /// <summary>The borrowed native <c>Player*</c>.</summary>
    public nint Player { get; init; }

    /// <summary>The player's name, as the server reports it.</summary>
    public string PlayerName { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, or an empty string.</summary>
    public string PlayerXuid { get; init; } = string.Empty;

    /// <summary>The world (dimension) name.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The moved stack's identifier.</summary>
    public string ItemType { get; init; } = string.Empty;

    /// <summary>The legacy container id the carrier reported.</summary>
    public int ContainerId { get; init; }

    /// <summary>The legacy container type value the carrier reported.</summary>
    public int ContainerType { get; init; }

    /// <summary>The container block's x coordinate.</summary>
    public int X { get; init; }

    /// <summary>The container block's y coordinate.</summary>
    public int Y { get; init; }

    /// <summary>The container block's z coordinate.</summary>
    public int Z { get; init; }

    /// <summary>Whether the transaction targeted a block container.</summary>
    public bool HasBlock { get; init; }

    /// <summary>The number of items the stack changed by.</summary>
    public int Amount { get; init; }

    /// <summary>The shim action value (0 Added, 1 Removed).</summary>
    public int Action { get; init; }

    /// <summary>The container-side slot, or <c>-1</c> when unknown.</summary>
    public int Slot { get; init; } = -1;

    /// <summary>The paired player-inventory slot, or <c>-1</c> when unknown.</summary>
    public int PlayerSlot { get; init; } = -1;

    /// <summary>The moved stack's metadata snapshot.</summary>
    public ItemMetaSnapshot Meta { get; init; } = ItemMetaSnapshot.Empty;
}

/// <summary>One container-side change in a pre-execution Bedrock transaction record.</summary>
internal sealed class BedrockContainerChangeRecord
{
    /// <summary>The container-side slot, or <c>-1</c> when unknown.</summary>
    public int Slot { get; init; } = -1;

    /// <summary>The paired player-inventory slot, or <c>-1</c> when unknown.</summary>
    public int PlayerSlot { get; init; } = -1;

    /// <summary>The moved stack's identifier.</summary>
    public string ItemType { get; init; } = string.Empty;

    /// <summary>The number of items the stack changes by.</summary>
    public int Amount { get; init; }

    /// <summary>The shim action value (0 Added, 1 Removed).</summary>
    public int Action { get; init; }

    /// <summary>The moved stack's metadata snapshot.</summary>
    public ItemMetaSnapshot Meta { get; init; } = ItemMetaSnapshot.Empty;

    /// <summary>The quantity the adapter writes back; defaults to <see cref="Amount"/>.</summary>
    public int WriteAmount { get; set; }
}

/// <summary>One pre-execution container transaction reported by the Bedrock shim.</summary>
internal sealed class BedrockContainerTransactionRecord
{
    /// <summary>The borrowed native <c>Player*</c>.</summary>
    public nint Player { get; init; }

    /// <summary>The player's name, as the server reports it.</summary>
    public string PlayerName { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, or an empty string.</summary>
    public string PlayerXuid { get; init; } = string.Empty;

    /// <summary>The world (dimension) name.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The legacy container id the carrier reported.</summary>
    public int ContainerId { get; init; }

    /// <summary>The legacy container type value the carrier reported.</summary>
    public int ContainerType { get; init; }

    /// <summary>The container block's x coordinate.</summary>
    public int X { get; init; }

    /// <summary>The container block's y coordinate.</summary>
    public int Y { get; init; }

    /// <summary>The container block's z coordinate.</summary>
    public int Z { get; init; }

    /// <summary>Whether the transaction targeted a block container.</summary>
    public bool HasBlock { get; init; }

    /// <summary>The transaction's container-side changes in carrier order.</summary>
    public IReadOnlyList<BedrockContainerChangeRecord> Changes { get; init; } =
        Array.Empty<BedrockContainerChangeRecord>();

    /// <summary>Whether the transaction should be rejected before execution.</summary>
    public bool Cancel { get; set; }
}

/// <summary>The Bedrock shim's container hook exports, behind an interface so tests can fake them.</summary>
internal interface IBedrockContainerBridge
{
    /// <summary>
    /// Installs the hooks and registers the single post-success sink and changing sink.
    /// </summary>
    int Attach(
        Action<BedrockContainerRecord> sink,
        Action<BedrockContainerTransactionRecord>? changing = null
    );

    /// <summary>Removes the hooks and waits for in-flight callbacks to leave.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
