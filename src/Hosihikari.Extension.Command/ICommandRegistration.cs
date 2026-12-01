namespace Hosihikari.Extension.Command;

/// <summary>A registered command.</summary>
/// <remarks>
/// Disposing drops the managed handler. It does not remove the command from the carrier: neither
/// projected carrier can unregister one, so the name stays taken and running it afterwards is a
/// no-op.
/// </remarks>
public interface ICommandRegistration : IDisposable
{
    /// <summary>The command name, without the leading slash.</summary>
    string Name { get; }
}
