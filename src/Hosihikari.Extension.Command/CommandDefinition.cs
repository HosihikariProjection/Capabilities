namespace Hosihikari.Extension.Command;

/// <summary>What to register: a name, a usage line and its arguments.</summary>
/// <param name="Name">The command name, without the leading slash.</param>
/// <param name="Description">The one-line description shown in the command list.</param>
/// <param name="Permission">The lowest level that may run it.</param>
/// <param name="Arguments">The arguments, in the order the player types them.</param>
public sealed record CommandDefinition(
    string Name,
    string Description,
    CommandPermission Permission = CommandPermission.Any,
    IReadOnlyList<CommandArgument>? Arguments = null
)
{
    /// <summary>The arguments, never null.</summary>
    public IReadOnlyList<CommandArgument> Arguments { get; init; } = Arguments ?? [];
}
