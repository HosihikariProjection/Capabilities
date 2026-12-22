namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The sign packet status codes returned by the Endstone shim.</summary>
internal enum EndstoneSignPacketStatus
{
    Ok = 0,
    InvalidArgument = 1,
    Ignored = 2,
    WrongThread = 5,
    InternalError = 6,
}

/// <summary>One parsed sign edit packet, copied out of the shim's buffers.</summary>
internal sealed class EndstoneSignEditRecord
{
    /// <summary>The edited sign block's x coordinate.</summary>
    public int X { get; init; }

    /// <summary>The edited sign block's y coordinate.</summary>
    public int Y { get; init; }

    /// <summary>The edited sign block's z coordinate.</summary>
    public int Z { get; init; }

    /// <summary>Whether the edited face is the front face.</summary>
    public bool IsFront { get; init; }

    /// <summary>The edited face's four lines in row order.</summary>
    public string[] Lines { get; init; } = [];
}

/// <summary>The shim's sign packet parsing exports, behind an interface so tests can fake them.</summary>
internal interface IEndstoneSignPacketBridge
{
    /// <summary>Handles an OpenSign packet send event, remembering its face for later edits.</summary>
    EndstoneSignPacketStatus Open(nint eventHandle);

    /// <summary>Parses a sign edit packet receive event, if it is one.</summary>
    EndstoneSignPacketStatus ReadEdit(nint eventHandle, out EndstoneSignEditRecord? record);

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
