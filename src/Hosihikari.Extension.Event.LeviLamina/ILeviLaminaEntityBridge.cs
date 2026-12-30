namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>The entity event kinds the LeviLamina shim reports.</summary>
internal enum LeviLaminaEntityKind
{
    EntitySpawn = 10,
    EntityRemove = 11,
    EntityExplode = 12,
    BlockExplode = 13,
}

/// <summary>One entity or explosion record the LeviLamina shim hands to the adapter.</summary>
/// <remarks>
/// Native pointers and string views are borrowed from the native callback and are copied into
/// managed strings while the callback runs. Setting <see cref="Cancel"/> asks the shim to cancel
/// the native action where the hook supports it; removal ignores the flag.
/// </remarks>
internal sealed class LeviLaminaEntityRecord
{
    /// <summary>The event kind, one of <see cref="LeviLaminaEntityKind"/>.</summary>
    public int Kind { get; init; }

    /// <summary>The borrowed native <c>Actor*</c>, or zero when the event has no actor.</summary>
    public nint Actor { get; init; }

    /// <summary>The event position's x block coordinate.</summary>
    public int X { get; init; }

    /// <summary>The event position's y block coordinate.</summary>
    public int Y { get; init; }

    /// <summary>The event position's z block coordinate.</summary>
    public int Z { get; init; }

    /// <summary>The entity's unique id, or zero when the carrier could not report one.</summary>
    public long EntityId { get; init; }

    /// <summary>The world (dimension) name.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The entity's type identifier, or empty when the carrier could not report one.</summary>
    public string EntityType { get; init; } = string.Empty;

    /// <summary>The exploding block's identifier, or empty when absent.</summary>
    public string BlockType { get; init; } = string.Empty;

    /// <summary>The exploding block's states as a JSON object, or empty when absent.</summary>
    public string BlockStates { get; init; } = string.Empty;

    /// <summary>Whether the native action should be cancelled.</summary>
    public bool Cancel { get; set; }
}

/// <summary>The LeviLamina shim's entity hook exports, behind an interface so tests can fake them.</summary>
internal interface ILeviLaminaEntityBridge
{
    /// <summary>Installs the hooks and registers the single sink; non-zero carries <see cref="LastError"/>.</summary>
    int Attach(Action<LeviLaminaEntityRecord> sink);

    /// <summary>Removes the hooks and waits for in-flight callbacks to leave.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
