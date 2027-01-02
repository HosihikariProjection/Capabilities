namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The event kinds the shim reports.</summary>
internal enum BedrockEventKind
{
    Join = 0,
    Leave = 1,
    Chat = 2,
    BlockBreak = 3,
    BlockPlace = 4,
    PlayerInteract = 5,
    PlayerCommand = 6,
    EntityDeath = 7,
    PlayerDropItem = 8,
    PlayerPickupItem = 9,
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
    ServerCommand = 24,
    ServerLoad = 25,
}

/// <summary>What the shim should do with the native handler call.</summary>
internal enum BedrockEventAction
{
    Allow = 0,
    Cancel = 1,
    Rewrite = 2,
}

/// <summary>One decoded event and the action the service chose for it.</summary>
internal sealed class BedrockEvent
{
    /// <summary>Which event fired.</summary>
    public required BedrockEventKind Kind { get; init; }

    /// <summary>The borrowed native player pointer, or zero when the event has none (mob death).</summary>
    public nint Player { get; init; }

    /// <summary>The player's name, as the server reports it; the console sender name for server commands.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, or an empty string.</summary>
    public string Xuid { get; init; } = string.Empty;

    /// <summary>The chat message, for <see cref="BedrockEventKind.Chat"/> only.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>The native rewrite buffer's byte capacity, for chat and command only.</summary>
    public int RewriteCapacity { get; init; }

    /// <summary>Set by the service when a handler cancelled the event.</summary>
    public bool Cancelled { get; set; }

    /// <summary>Set by the service when a handler replaced a chat message.</summary>
    public string? RewrittenMessage { get; set; }

    /// <summary>Set by the service when a handler replaced a command line.</summary>
    public string? RewrittenCommand { get; set; }

    /// <summary>The borrowed native killer player pointer, for death only; zero when none.</summary>
    public nint Killer { get; init; }

    /// <summary>The killer player's name, for death only; empty when none.</summary>
    public string KillerName { get; init; } = string.Empty;

    /// <summary>The killer player's Xbox user id, for death only; empty when none.</summary>
    public string KillerXuid { get; init; } = string.Empty;

    /// <summary>The world (dimension) name.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The block or entity x coordinate.</summary>
    public int X { get; init; }

    /// <summary>The block or entity y coordinate.</summary>
    public int Y { get; init; }

    /// <summary>The block or entity z coordinate.</summary>
    public int Z { get; init; }

    /// <summary>The block's identifier, for block, block interaction and block explosion events.</summary>
    public string BlockType { get; init; } = string.Empty;

    /// <summary>The block states as a JSON object, for block, block interaction and block explosion events.</summary>
    public string BlockStates { get; init; } = string.Empty;

    /// <summary>The cook source item identifier, for block cook events on version 9 shims; empty when absent.</summary>
    public string SourceItemType { get; init; } = string.Empty;

    /// <summary>The cook result item identifier, for block cook events on version 9 shims; empty when absent.</summary>
    public string ResultItemType { get; init; } = string.Empty;

    /// <summary>
    /// The piston's contract block-face direction, for piston events on version 9 shims;
    /// <c>-1</c> when unknown.
    /// </summary>
    public int Direction { get; init; } = -1;

    /// <summary>The cook source stack amount, for block cook events on version 9 shims.</summary>
    public int SourceAmount { get; init; }

    /// <summary>The cook result stack amount, for block cook events on version 9 shims.</summary>
    public int ResultAmount { get; init; }

    /// <summary>
    /// The world-event state from the version 10 tail: <c>0</c>/<c>1</c> for weather and thunder
    /// changes, and <c>0</c> for chunk, server and older records.
    /// </summary>
    public int State { get; init; }

    /// <summary>The item's identifier, for block break/place (the held item), drop and pickup events, and player interaction.</summary>
    public string ItemType { get; init; } = string.Empty;

    /// <summary>The item count, for drop and pickup events.</summary>
    public int Amount { get; init; }

    /// <summary>The stack's legacy data/aux value, for drop and pickup events on version 6 shims.</summary>
    public int ItemData { get; init; }

    /// <summary>
    /// The favored destination slot hint for pickup, or <c>-1</c> when unknown, for drop events
    /// and on older shims.
    /// </summary>
    public int ItemSlot { get; init; } = -1;

    /// <summary>The stack's custom display name, for drop and pickup events.</summary>
    public string ItemDisplayName { get; init; } = string.Empty;

    /// <summary>
    /// The stack's lore lines as a JSON array string, for drop and pickup events on version 6
    /// shims.
    /// </summary>
    public string ItemLore { get; init; } = string.Empty;

    /// <summary>Whether an interaction targeted a block.</summary>
    public bool HasBlock { get; init; }

    /// <summary>The native interaction action value (0 left block, 1 right block, 2 left air, 3 right air).</summary>
    public int InteractAction { get; init; }

    /// <summary>The interacted block face (-1 unknown, 0 down, 1 up, 2 north, 3 south, 4 west, 5 east).</summary>
    public int Face { get; init; } = -1;

    /// <summary>Whether the interaction reported a clicked position.</summary>
    public bool HasClickedPosition { get; init; }

    /// <summary>The clicked position's x coordinate, relative to the block corner (0..1).</summary>
    public float ClickedX { get; init; }

    /// <summary>The clicked position's y coordinate, relative to the block corner (0..1).</summary>
    public float ClickedY { get; init; }

    /// <summary>The clicked position's z coordinate, relative to the block corner (0..1).</summary>
    public float ClickedZ { get; init; }

    /// <summary>The replaced block's x coordinate, for block place only.</summary>
    public int ReplacedX { get; init; }

    /// <summary>The replaced block's y coordinate, for block place only.</summary>
    public int ReplacedY { get; init; }

    /// <summary>The replaced block's z coordinate, for block place only.</summary>
    public int ReplacedZ { get; init; }

    /// <summary>The replaced block's identifier, for block place only; empty when absent.</summary>
    public string ReplacedBlockType { get; init; } = string.Empty;

    /// <summary>The replaced block's states as a JSON object, for block place only.</summary>
    public string ReplacedBlockStates { get; init; } = string.Empty;

    /// <summary>The against block's x coordinate, for block place only.</summary>
    public int AgainstX { get; init; }

    /// <summary>The against block's y coordinate, for block place only.</summary>
    public int AgainstY { get; init; }

    /// <summary>The against block's z coordinate, for block place only.</summary>
    public int AgainstZ { get; init; }

    /// <summary>The against block's identifier, for block place only; empty when absent.</summary>
    public string AgainstBlockType { get; init; } = string.Empty;

    /// <summary>The against block's states as a JSON object, for block place only.</summary>
    public string AgainstBlockStates { get; init; } = string.Empty;

    /// <summary>Whether the dead entity is a player.</summary>
    public bool IsPlayer { get; init; }

    /// <summary>The dead entity's type identifier, for death only.</summary>
    public string EntityType { get; init; } = string.Empty;

    /// <summary>The entity's unique id, for spawn, remove and entity explosion events on version 7 shims; zero when none.</summary>
    public long EntityId { get; init; }

    /// <summary>The knockback source entity's unique id, for knockback events on version 8 shims; zero when none.</summary>
    public long SourceEntityId { get; init; }

    /// <summary>The knockback source entity's type identifier, for knockback events on version 8 shims; empty when none.</summary>
    public string SourceEntityType { get; init; } = string.Empty;

    /// <summary>The knockback delta x component, for knockback events on version 8 shims.</summary>
    public float KnockbackX { get; init; }

    /// <summary>The knockback delta y component, for knockback events on version 8 shims.</summary>
    public float KnockbackY { get; init; }

    /// <summary>The knockback delta z component, for knockback events on version 8 shims.</summary>
    public float KnockbackZ { get; init; }

    /// <summary>The teleport origin x coordinate, for teleport events on version 8 shims.</summary>
    public float FromX { get; init; }

    /// <summary>The teleport origin y coordinate, for teleport events on version 8 shims.</summary>
    public float FromY { get; init; }

    /// <summary>The teleport origin z coordinate, for teleport events on version 8 shims.</summary>
    public float FromZ { get; init; }

    /// <summary>The teleport origin yaw in degrees, for teleport events on version 8 shims.</summary>
    public float FromYaw { get; init; }

    /// <summary>The teleport origin pitch in degrees, for teleport events on version 8 shims.</summary>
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

    /// <summary>The damage type identifier, for death only.</summary>
    public string DamageType { get; init; } = string.Empty;

    /// <summary>The killing entity's unique id, for death only; zero when none.</summary>
    public long KillerEntityId { get; init; }

    /// <summary>The killing entity's type identifier, for death only; empty when none.</summary>
    public string KillerEntityType { get; init; } = string.Empty;

    /// <summary>
    /// The death message text (a literal message or translation key), for player death only.
    /// </summary>
    public string DeathMessage { get; init; } = string.Empty;

    /// <summary>
    /// The death message translation parameters as a JSON array string, for player death only.
    /// </summary>
    public string DeathMessageParameters { get; init; } = string.Empty;

    /// <summary>The command line, for player and server command events only.</summary>
    public string Command { get; init; } = string.Empty;
}

/// <summary>The shim's event exports, behind an interface so tests can fake them.</summary>
internal interface IBedrockEventBridge
{
    /// <summary>Installs the hooks and registers the single sink; non-zero carries <see cref="LastError"/>.</summary>
    int Attach(Action<BedrockEvent> sink);

    /// <summary>Removes the hooks and waits for in-flight callbacks to leave.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
