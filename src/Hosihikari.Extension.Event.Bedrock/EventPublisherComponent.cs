using System.Runtime.Loader;
using Hosihikari.Binding.Bedrock.Interop;
using InteropActor = Hosihikari.Binding.Bedrock.Interop.Actor;
using Microsoft.Extensions.Logging;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>Installs the event capability on the self-hosted Bedrock carrier.</summary>
/// <remarks>
/// Loads the shim beside this assembly and attaches the shim's event hooks and, when exported,
/// its container transaction hooks. A missing shim or a failed attach logs and leaves the
/// capability unavailable; startup never aborts on it. The host does not call
/// <see cref="StopAsync"/> on every shutdown, so the load context's unload also detaches the
/// hooks.
/// </remarks>
public sealed class EventPublisherComponent : ICarrierComponent
{
    private BedrockEventService? _service;
    private BedrockContainerService? _containerService;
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

            StartContainerService(context);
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

        _containerService?.Stop();
        _containerService = null;
        _service?.Stop();
        _service = null;
        return ValueTask.CompletedTask;
    }

    private void OnUnloading(AssemblyLoadContext context)
    {
        _containerService?.Stop();
        _containerService = null;
        _service?.Stop();
    }

    private void StartContainerService(ICarrierComponentContext context)
    {
        try
        {
            var bridge = new BedrockContainerBridge(
                BedrockContainerBridge.DefaultPath,
                message => context.Logger.LogWarning("{Message}", message)
            );
            var service = new BedrockContainerService(
                bridge,
                context.Events,
                ResolveContainerType,
                message => context.Logger.LogWarning("{Message}", message)
            );
            service.Start();
            _containerService = service;
        }
        catch (Exception exception)
        {
            context.Logger.LogWarning(
                exception,
                "The Bedrock container bridge could not be attached; container transaction events are unavailable."
            );
        }
    }

    private static string ResolveContainerType(nint player, int x, int y, int z)
    {
        if (player == 0)
        {
            return string.Empty;
        }

        var actor = InteropActor.Borrow(player);
        return actor.getDimensionBlockSource().getBlock(x, y, z).getName().getString();
    }
}
