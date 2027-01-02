namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>The entity event kinds the LeviLamina shim reports.</summary>
internal enum LeviLaminaEntityKind
{
    EntitySpawn = 10,
    EntityRemove = 11,
    EntityExplode = 12,
    BlockExplode = 13,
    EntityKnockback = 14,
    EntityTeleport = 15,
    BlockCook = 16,
    BlockPistonExtend = 17,
    BlockPistonRetract = 18,
    LeavesDecay = 19,
    ChunkLoad = 20,
    ChunkUnload = 21,
    WeatherChange = 22,
    ThunderChange = 23,
}

/// <summary>One entity or explosion record the LeviLamina shim hands to the adapter.</summary>
/// <remarks>
/// Native pointers and string views are borrowed from the native callback and are copied into
/// managed strings while the callback runs. Setting <see cref="Cancel"/> asks the shim to cancel
/// the native action where the hook supports it; removal ignores the flag. The source, knockback
/// and location fields come from the version 2 record tail and stay at their defaults for
/// version 1 records. The cook item snapshots and piston direction come from the version 3 tail
/// and stay at their defaults for version 1 and 2 records. The world-event <see cref="State"/>
/// comes from the version 4 tail and stays <c>0</c> for older records. Chunk events reuse
/// <see cref="X"/> and <see cref="Z"/> as the chunk coordinates with <see cref="Y"/> zero. A
/// teleport's <see cref="ToX"/> and related destination fields are copied back to the native
/// record by the bridge when a handler replaces the destination. The piston direction is the
/// contract block-face value and is not inverted by the adapter.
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

    /// <summary>The knockback source entity's unique id, or zero when no source was reported.</summary>
    public long SourceEntityId { get; init; }

    /// <summary>The knockback source entity's type identifier, or empty when no source was reported.</summary>
    public string SourceEntityType { get; init; } = string.Empty;

    /// <summary>The knockback delta x component.</summary>
    public float KnockbackX { get; init; }

    /// <summary>The knockback delta y component.</summary>
    public float KnockbackY { get; init; }

    /// <summary>The knockback delta z component.</summary>
    public float KnockbackZ { get; init; }

    /// <summary>The teleport origin x coordinate.</summary>
    public float FromX { get; init; }

    /// <summary>The teleport origin y coordinate.</summary>
    public float FromY { get; init; }

    /// <summary>The teleport origin z coordinate.</summary>
    public float FromZ { get; init; }

    /// <summary>The teleport origin yaw in degrees.</summary>
    public float FromYaw { get; init; }

    /// <summary>The teleport origin pitch in degrees.</summary>
    public float FromPitch { get; init; }

    /// <summary>The teleport destination x coordinate; a replacement is written back to the shim.</summary>
    public float ToX { get; set; }

    /// <summary>The teleport destination y coordinate; a replacement is written back to the shim.</summary>
    public float ToY { get; set; }

    /// <summary>The teleport destination z coordinate; a replacement is written back to the shim.</summary>
    public float ToZ { get; set; }

    /// <summary>The teleport destination yaw in degrees; a replacement is written back to the shim.</summary>
    public float ToYaw { get; set; }

    /// <summary>The teleport destination pitch in degrees; a replacement is written back to the shim.</summary>
    public float ToPitch { get; set; }

    /// <summary>The cook source item's identifier, or empty when absent, from the version 3 tail.</summary>
    public string SourceItemType { get; init; } = string.Empty;

    /// <summary>The cook result item's identifier, or empty when absent, from the version 3 tail.</summary>
    public string ResultItemType { get; init; } = string.Empty;

    /// <summary>
    /// The piston's contract block-face direction, from the version 3 tail; <c>-1</c> when unknown.
    /// </summary>
    public int Direction { get; init; } = -1;

    /// <summary>The cook source stack amount, from the version 3 tail.</summary>
    public int SourceAmount { get; init; }

    /// <summary>The cook result stack amount, from the version 3 tail.</summary>
    public int ResultAmount { get; init; }

    /// <summary>
    /// The world-event state from the version 4 tail: <c>0</c>/<c>1</c> for weather and thunder
    /// changes, and <c>0</c> for chunk events and older records.
    /// </summary>
    public int State { get; init; }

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
