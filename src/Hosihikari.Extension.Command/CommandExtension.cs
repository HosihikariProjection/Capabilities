using System.Reflection;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Command;

/// <summary>Entry point for the command capability.</summary>
/// <remarks>
/// The plugin package carries the adapter for its carrier; the first call probes the known
/// adapter assemblies in the fixed order below and keeps the one that registers itself. Exactly
/// one adapter is expected per carrier in a process: the LeviLamina adapter registers from its
/// module initializer, while the Endstone and Bedrock adapters register from their carrier
/// components, so a package carrying more than one would be decided by this list's order. A
/// plugin that carries no adapter for the running carrier gets
/// <see cref="CarrierCapabilityUnavailableException"/>.
/// </remarks>
public static class CommandExtension
{
    private static readonly string[] AdapterAssemblies =
    [
        "Hosihikari.Extension.Command.LeviLamina",
        "Hosihikari.Extension.Command.Endstone",
        "Hosihikari.Extension.Command.Bedrock",
    ];

    private static readonly Lock Gate = new();
    private static ICommandService? _service;

    /// <summary>Whether the current carrier can register commands.</summary>
    public static bool IsAvailable
    {
        get
        {
            try
            {
                _ = Service;
                return true;
            }
            catch (CarrierCapabilityUnavailableException)
            {
                return false;
            }
        }
    }

    /// <summary>The carrier's command service.</summary>
    /// <exception cref="CarrierCapabilityUnavailableException">No adapter is present.</exception>
    public static ICommandService Service
    {
        get
        {
            var service = Volatile.Read(ref _service);
            if (service is not null)
            {
                return service;
            }

            lock (Gate)
            {
                foreach (var name in AdapterAssemblies)
                {
                    try
                    {
                        Assembly.Load(name);
                    }
                    catch (Exception)
                    {
                        // A carrier whose adapter is absent simply fails to load; keep probing.
                    }

                    service = Volatile.Read(ref _service);
                    if (service is not null)
                    {
                        return service;
                    }
                }

                throw new CarrierCapabilityUnavailableException("Command", "the current carrier");
            }
        }
    }

    /// <summary>The semantic flags the current carrier applies.</summary>
    /// <exception cref="CarrierCapabilityUnavailableException">No adapter is present.</exception>
    public static CommandFlag SupportedFlags => Service.SupportedFlags;

    /// <summary>Registers a command.</summary>
    /// <param name="definition">The name, description, permission and arguments.</param>
    /// <param name="handler">Runs when the command is invoked.</param>
    public static ICommandRegistration Register(
        CommandDefinition definition,
        Action<CommandContext> handler
    ) => Service.Register(definition, handler);

    /// <summary>Registers the adapter for the running carrier.</summary>
    /// <remarks>Called by an adapter's component; plugins never call it.</remarks>
    public static void Use(ICommandService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        Interlocked.Exchange(ref _service, service);
    }
}
