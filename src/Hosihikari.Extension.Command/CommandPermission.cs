namespace Hosihikari.Extension.Command;

/// <summary>The permission a player needs to run a command.</summary>
/// <remarks>
/// Mirrors the engine's levels rather than naming a carrier type, so a contract assembly names no
/// carrier type. The order is the engine's own, lowest first.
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

    /// <summary>The owner, the highest level a player can hold.</summary>
    Owner = 4,

    /// <summary>Engine-internal level, above every player level; not typeable by a player.</summary>
    Internal = 5,
}
