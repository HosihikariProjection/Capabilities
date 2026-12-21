namespace Hosihikari.Extension.Command;

/// <summary>What to register: a name, a usage line and its arguments.</summary>
/// <param name="Name">The command name, without the leading slash.</param>
/// <param name="Description">The one-line description shown in the command list.</param>
/// <param name="Permission">The lowest level that may run it.</param>
/// <param name="Arguments">The arguments, in the order the player types them.</param>
/// <param name="Flags">Semantic flags such as <see cref="CommandFlag.NotCheat"/>.</param>
/// <remarks>
/// The carrier applies the permission and the flags only when the name is first registered;
/// registering an existing name again keeps what the first registration set. The handler, however,
/// is the caller's: a re-registration replaces it. A carrier may support only a subset of the
/// flags it accepts; see <see cref="ICommandService.SupportedFlags"/>.
/// </remarks>
public sealed record CommandDefinition(
    string Name,
    string Description,
    CommandPermission Permission = CommandPermission.Any,
    IReadOnlyList<CommandArgument>? Arguments = null,
    CommandFlag Flags = CommandFlag.None
)
{
    /// <summary>The arguments, never null.</summary>
    public IReadOnlyList<CommandArgument> Arguments { get; init; } = Arguments ?? [];

    /// <summary>Throws when the definition cannot be registered.</summary>
    /// <remarks>
    /// Adapters call this before touching the carrier; it is public so a consumer can fail fast at
    /// the definition site instead of at registration.
    /// </remarks>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new ArgumentException("A command needs a name.", nameof(Name));
        }

        if (!Enum.IsDefined(Permission))
        {
            throw new ArgumentOutOfRangeException(nameof(Permission), Permission, "Unknown command permission level.");
        }

        if ((Flags & ~CommandFlag.All) != CommandFlag.None)
        {
            throw new ArgumentOutOfRangeException(nameof(Flags), Flags, "Unknown command flag bits.");
        }

        for (var index = 0; index < Arguments.Count; index++)
        {
            var argument = Arguments[index];
            if (
                argument.Kind == CommandArgumentKind.Message
                && (!argument.Required || index != Arguments.Count - 1)
            )
            {
                throw new ArgumentException(
                    "A Message argument captures the rest of the line and must be the last required argument.",
                    nameof(Arguments)
                );
            }
        }
    }
}
