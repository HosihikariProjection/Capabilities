namespace Hosihikari.Extension.Command;

/// <summary>A registered command.</summary>
/// <remarks>
/// Disposing drops the managed handler. It does not remove the command from the carrier: neither
/// projected carrier can unregister one, so the name stays taken for the life of the process and a
/// later invocation answers <c>&lt;name&gt;: unregistered</c> instead of running anything.
/// Re-registering the same name and argument shape replaces the handler.
/// </remarks>
public interface ICommandRegistration : IDisposable
{
    /// <summary>The command name, without the leading slash.</summary>
    string Name { get; }
}
