namespace Hosihikari.Extension.Command;

/// <summary>Registers commands with the current carrier.</summary>
/// <remarks>
/// A carrier registers a command once and cannot take it back, so a name is taken for the life of
/// the process; registering a name twice returns the existing one from the carrier's side and keeps
/// the permission and flags of the first registration.
/// </remarks>
public interface ICommandService
{
    /// <summary>Whether the carrier can register commands at all.</summary>
    bool IsAvailable { get; }

    /// <summary>The semantic flags this carrier applies.</summary>
    /// <remarks>
    /// Flags outside this mask are accepted by <see cref="Register"/> but have no effect on this
    /// carrier.
    /// </remarks>
    CommandFlag SupportedFlags { get; }

    /// <summary>Registers a command.</summary>
    /// <param name="definition">The name, description, permission and arguments.</param>
    /// <param name="handler">Runs when the command is invoked.</param>
    ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler);
}
