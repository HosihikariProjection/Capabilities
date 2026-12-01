namespace Hosihikari.Extension.Command;

/// <summary>One argument a command takes.</summary>
/// <param name="Name">The name the handler reads it by; also what the player sees in the usage.</param>
/// <param name="Kind">The type the carrier parses it as.</param>
/// <param name="Required">
/// Whether the argument must be supplied. An optional argument may be omitted, and reading one
/// that was omitted throws rather than returning a default.
/// </param>
public sealed record CommandArgument(string Name, CommandArgumentKind Kind, bool Required = true);
