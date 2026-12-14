using System.Runtime.Loader;
using Hosihikari.Carrier;
using Microsoft.Extensions.Logging;

namespace Hosihikari.Extension.Async.Bedrock;

/// <summary>Installs the async capability on the self-hosted Bedrock carrier.</summary>
/// <remarks>
/// Loads the shim beside this assembly and attaches the server-tick pump. A missing shim or a
/// failed attach logs and leaves the capability unregistered; startup never aborts on it. The
/// host does not call <see cref="StopAsync"/> on every shutdown, so the load context's unload
/// also detaches the hook.
/// </remarks>
public sealed class AsyncServiceComponent : ICarrierComponent
{
    private BedrockAsyncService? _service;
    private AssemblyLoadContext? _loadContext;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_service is not null)
        {
            throw new InvalidOperationException("The async service is already started.");
        }

        try
        {
            var shimPath = BedrockAsyncBridge.DefaultPath;
            if (!File.Exists(shimPath))
            {
                throw new FileNotFoundException("The Bedrock binding shim is missing.", shimPath);
            }

            var bridge = new BedrockAsyncBridge(shimPath);
            var service = new BedrockAsyncService(
                bridge,
                message => context.Logger.LogWarning("{Message}", message)
            );
            service.Start();
            _service = service;
            _loadContext = AssemblyLoadContext.GetLoadContext(
                typeof(AsyncServiceComponent).Assembly
            );
            if (_loadContext is not null)
            {
                _loadContext.Unloading += OnUnloading;
            }

            AsyncExtension.Use(service);
            context.Logger.LogInformation("The async adapter is ready.");
        }
        catch (Exception exception)
        {
            context.Logger.LogError(exception, "The async adapter could not be installed.");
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
