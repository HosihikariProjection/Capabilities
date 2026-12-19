using System.Runtime.Loader;
using Hosihikari.Carrier;
using Microsoft.Extensions.Logging;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>Installs the event capability on the self-hosted Bedrock carrier.</summary>
/// <remarks>
/// Loads the shim beside this assembly and attaches the shim's event hooks. A missing shim or a
/// failed attach logs and leaves the capability unavailable; startup never aborts on it. The
/// host does not call <see cref="StopAsync"/> on every shutdown, so the load context's unload
/// also detaches the hooks.
/// </remarks>
public sealed class EventPublisherComponent : ICarrierComponent
{
    private BedrockEventService? _service;
    private AssemblyLoadContext? _loadContext;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_service is not null)
        {
            throw new InvalidOperationException("The event publisher is already started.");
        }

        try
        {
            var shimPath = BedrockEventBridge.DefaultPath;
            if (!File.Exists(shimPath))
            {
                throw new FileNotFoundException("The Bedrock binding shim is missing.", shimPath);
            }

            var bridge = new BedrockEventBridge(
                shimPath,
                message => context.Logger.LogWarning("{Message}", message)
            );
            var service = new BedrockEventService(
                bridge,
                context.Events,
                message => context.Logger.LogWarning("{Message}", message)
            );
            service.Start();
            _service = service;
            _loadContext = AssemblyLoadContext.GetLoadContext(
                typeof(EventPublisherComponent).Assembly
            );
            if (_loadContext is not null)
            {
                _loadContext.Unloading += OnUnloading;
            }

            context.Logger.LogInformation("The event adapter is ready.");
        }
        catch (Exception exception)
        {
            context.Logger.LogError(exception, "The event adapter could not be installed.");
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        if (_loadContext is not null)
        {
            _loadContext.Unloading -= OnUnloading;
            _loadContext = null;
        }

        _service?.Stop();
        _service = null;
        return ValueTask.CompletedTask;
    }

    private void OnUnloading(AssemblyLoadContext context) => _service?.Stop();
}
