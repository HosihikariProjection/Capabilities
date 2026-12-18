namespace Hosihikari.Extension.Command;

/// <summary>The type of a command argument.</summary>
/// <remarks>
/// Deliberately small: these are the kinds a carrier can read back as a managed value. The
/// game's richer parameter types (selectors, block positions, item stacks) are not here yet.
/// </remarks>
public enum CommandArgumentKind
{
    /// <summary>A whole number.</summary>
    Integer,

    /// <summary>A floating point number.</summary>
    Float,

    /// <summary>A boolean.</summary>
    Boolean,

    /// <summary>A piece of text.</summary>
    String,

    /// <summary>
    /// Raw text reaching the end of the command line. Must be the last required argument; the
    /// carrier passes the remainder as one string for the handler to split. Carriers without a
    /// greedy-tail parameter reject this kind at registration with
    /// <see cref="NotSupportedException"/> (Endstone maps it to its <c>message</c> parameter type).
    /// </summary>
    Message,
}
