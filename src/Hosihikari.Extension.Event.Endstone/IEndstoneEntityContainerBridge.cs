namespace Hosihikari.Extension.Event.Endstone;

/// <summary>Status codes returned by the Endstone shim's entity-container read exports.</summary>
internal enum EndstoneEntityContainerStatus
{
    /// <summary>The read succeeded; an empty snapshot means the container is empty.</summary>
    Ok = 0,

    /// <summary>An argument was null or out of range, or the output buffer was too small.</summary>
    InvalidArgument = 1,

    /// <summary>No dimension with that name exists.</summary>
    UnknownWorld = 2,

    /// <summary>The block is not an item frame, or the actor has no readable equipment.</summary>
    NotFound = 3,

    /// <summary>The read ran off the server thread.</summary>
    WrongThread = 5,

    /// <summary>The native read failed or the carrier layout did not match.</summary>
    InternalError = 6,
}

/// <summary>One item stack read from an entity-owned container.</summary>
/// <param name="ItemType">The item identifier, or empty when the slot is empty.</param>
/// <param name="Amount">The stack count, or zero when the slot is empty.</param>
internal readonly record struct EndstoneItemStackSnapshot(string ItemType, int Amount)
{
    /// <summary>An empty stack snapshot.</summary>
    internal static EndstoneItemStackSnapshot Empty => new(string.Empty, 0);

    /// <summary>Whether the snapshot carries an item.</summary>
    internal bool HasItem => Amount > 0 && ItemType.Length > 0;
}

/// <summary>The shim's entity-container exports, behind an interface so tests can fake them.</summary>
internal interface IEndstoneEntityContainerBridge
{
    /// <summary>Reads the framed item at a block position.</summary>
    EndstoneEntityContainerStatus ReadItemFrame(
        string world,
        int x,
        int y,
        int z,
        out EndstoneItemStackSnapshot item
    );

    /// <summary>Reads one armor-stand equipment slot in CoreProtect order (0 feet .. 5 off hand).</summary>
    EndstoneEntityContainerStatus ReadEquipment(
        nint actor,
        int slot,
        out EndstoneItemStackSnapshot item
    );

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
