using System.Runtime.Loader;
using Hosihikari.Carrier;
using Microsoft.Extensions.Logging;

namespace Hosihikari.Extension.Hook.Bedrock;

/// <summary>Installs the hook capability on the self-hosted Bedrock carrier.</summary>
/// <remarks>
/// Loads the shim beside this assembly and registers the detour service. A missing shim logs and
/// leaves the capability unregistered; startup never aborts on it. Hooks still installed when
/// the load context unloads are removed there.
/// </remarks>
public sealed class HookServiceComponent : ICarrierComponent
{
    private BedrockHookService? _service;
    private AssemblyLoadContext? _loadContext;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_service is not null)
        {
            throw new InvalidOperationException("The hook service is already started.");
        }

        try
        {
            var shimPath = BedrockHookBridge.DefaultPath;
            if (!File.Exists(shimPath))
            {
                throw new FileNotFoundException("The Bedrock binding shim is missing.", shimPath);
            }

            var service = new BedrockHookService(new BedrockHookBridge(shimPath));
            _service = service;
            _loadContext = AssemblyLoadContext.GetLoadContext(
                typeof(HookServiceComponent).Assembly
            );
            if (_loadContext is not null)
            {
                _loadContext.Unloading += OnUnloading;
            }

            HookExtension.Use(service);
            context.Logger.LogInformation("The hook adapter is ready.");
        }
        catch (Exception exception)
        {
            context.Logger.LogError(exception, "The hook adapter could not be installed.");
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
