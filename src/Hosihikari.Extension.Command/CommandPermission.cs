namespace Hosihikari.Extension.Command;

/// <summary>The permission a player needs to run a command.</summary>
/// <remarks>
/// Mirrors the carrier levels rather than the game's enum, so a contract assembly names no
/// carrier type. The order is the carrier's own, lowest first.
/// </remarks>
public enum CommandPermission
{
    /// <summary>Anyone, including a command block.</summary>
    Any = 0,

    /// <summary>Operators and above.</summary>
    GameDirectors = 1,

    /// <summary>Server operators.</summary>
    Admin = 2,

    /// <summary>The host of a dedicated server.</summary>
    Host = 3,

    /// <summary>The owner, the highest level.</summary>
    Owner = 4,
}
