namespace Hosihikari.Extension.Command;

/// <summary>Engine flags attached to a command registration.</summary>
/// <remarks>
/// Mirrors the engine's <c>CommandFlagValue</c> bitmask
/// (<c>Third/LeviLamina-v26.60.12/src/mc/server/commands/CommandFlag.h</c>); the values are engine
/// ABI and must not be renumbered. <see cref="Hidden"/> and <see cref="Removed"/> are unions of
/// other bits, not independent ones.
/// </remarks>
[Flags]
public enum CommandFlag : ushort
{
    /// <summary>No flag.</summary>
    None = 0,

    /// <summary>The command clears its own usages on run.</summary>
    UsageTest = 1 << 0,

    /// <summary>Hidden from the command list for command blocks.</summary>
    HiddenFromCommandBlockOrigin = 1 << 1,

    /// <summary>Hidden from the command list for players.</summary>
    /// <remarks>
    /// A player origin does not merely lose the entry: the parser filters the command out and a run
    /// from a player answers the engine's permission error (observed on 26.60.12).
    /// </remarks>
    HiddenFromPlayerOrigin = 1 << 2,

    /// <summary>Hidden from the command list for automation origins.</summary>
    HiddenFromAutomationOrigin = 1 << 3,

    /// <summary>The command runs on the local thread only.</summary>
    SyncLocal = 1 << 4,

    /// <summary>Kept out of <c>execute</c> subshells.</summary>
    ExecuteDisallowed = 1 << 5,

    /// <summary>The reply is a message rather than a result.</summary>
    TypeMessage = 1 << 6,

    /// <summary>Not a cheat: stays usable where cheat gating applies.</summary>
    NotCheat = 1 << 7,

    /// <summary>The overload runs asynchronously.</summary>
    Async = 1 << 8,

    /// <summary>Hidden from the editor client.</summary>
    NoEditor = 1 << 9,

    /// <summary>Mask of every defined bit (the aliases below are unions, not extra bits).</summary>
    All = UsageTest
        | HiddenFromCommandBlockOrigin
        | HiddenFromPlayerOrigin
        | HiddenFromAutomationOrigin
        | SyncLocal
        | ExecuteDisallowed
        | TypeMessage
        | NotCheat
        | Async
        | NoEditor,

    /// <summary>Hidden from both players and command blocks (their two bits at once).</summary>
    Hidden = HiddenFromCommandBlockOrigin | HiddenFromPlayerOrigin,

    /// <summary>Hidden from every origin (the <see cref="Hidden"/> bits plus automation).</summary>
    Removed = Hidden | HiddenFromAutomationOrigin,
}
