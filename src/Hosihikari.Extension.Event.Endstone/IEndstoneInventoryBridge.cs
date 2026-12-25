namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The shim's inventory event exports, behind an interface so tests can fake them.</summary>
internal interface IEndstoneInventoryBridge
{
    /// <summary>Installs the inventory hook and hands each observed event to the sink.</summary>
    int Attach(Action<EndstoneInventoryRecord> sink);

    /// <summary>Removes the inventory hook and waits for in-flight callbacks to drain.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}

/// <summary>One player inventory event decoded from the shim's event record.</summary>
/// <remarks>
/// Mirrors <c>HosihikariInventoryEvent</c> in the Endstone shim's <c>inventory_bridge.h</c>; strings
/// are copied out of the borrowed native views.
/// </remarks>
internal sealed class EndstoneInventoryRecord
{
    /// <summary>0 for an opened container, 1 for a closed container, 2 for a slot change, 3 for a craft.</summary>
    public int Kind { get; init; }

    /// <summary>The Bedrock <c>Player*</c>, borrowed for the callback only.</summary>
    public nint Player { get; init; }

    /// <summary>The player's name at the time of the event.</summary>
    public string PlayerName { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, possibly empty.</summary>
    public string PlayerXuid { get; init; } = string.Empty;

    /// <summary>The dimension name, possibly empty.</summary>
    public string World { get; init; } = string.Empty;

    /// <summary>The block x coordinate for open/craft when <see cref="HasBlock"/> is true.</summary>
    public int X { get; init; }

    /// <summary>The block y coordinate for open/craft when <see cref="HasBlock"/> is true.</summary>
    public int Y { get; init; }

    /// <summary>The block z coordinate for open/craft when <see cref="HasBlock"/> is true.</summary>
    public int Z { get; init; }

    /// <summary>Whether <see cref="X"/>/<see cref="Y"/>/<see cref="Z"/> describe a block container or craft block.</summary>
    public bool HasBlock { get; init; }

    /// <summary>The Bedrock legacy container type value, or -1 when unreadable.</summary>
    public int ContainerTypeId { get; init; } = -1;

    /// <summary>The player-inventory slot number for a slot change.</summary>
    public int Slot { get; init; }

    /// <summary>The new stack count for a slot change, or the crafted stack count for a craft.</summary>
    public int Amount { get; init; }

    /// <summary>The new stack data/aux value for a slot change, or the crafted stack data value for a craft.</summary>
    public int Data { get; init; }

    /// <summary>The previous stack count for a slot change.</summary>
    public int PreviousAmount { get; init; }

    /// <summary>The previous stack data/aux value for a slot change.</summary>
    public int PreviousData { get; init; }

    /// <summary>Whether a slot change only adjusted the stack count.</summary>
    public bool IsQuantityChangedOnly { get; init; }

    /// <summary>The opened entity container's unique id, or 0 for a block container or unknown.</summary>
    public long EntityId { get; init; }

    /// <summary>The new stack (or crafted stack) item identifier.</summary>
    public string ItemType { get; init; } = string.Empty;

    /// <summary>The previous stack item identifier for a slot change.</summary>
    public string PreviousItemType { get; init; } = string.Empty;
}
