using Hosihikari.Carrier;
using Microsoft.Extensions.Logging;

namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>Installs the UI capability on the self-hosted Bedrock carrier.</summary>
/// <remarks>
/// Binds the form exports of the shim that sits beside this assembly (the same file the command
/// component loads), registers the service, then attaches the response hook. A missing shim or a
/// failed attach logs and leaves the capability unregistered; startup never aborts on it.
/// </remarks>
public sealed class UiServiceComponent : ICarrierComponent
{
    private BedrockUiService? _service;
    private BedrockBridge? _bridge;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_service is not null)
        {
            throw new InvalidOperationException("The UI service is already started.");
        }

        try
        {
            var shimPath = BedrockBridge.DefaultPath;
            if (!File.Exists(shimPath))
            {
                throw new FileNotFoundException("The Bedrock binding shim is missing.", shimPath);
            }

            var bridge = new BedrockBridge(shimPath);
            var transport = new NativeFormTransport(bridge);
            var service = new BedrockUiService(
                bridge,
                transport,
                message => context.Logger.LogWarning("{Message}", message)
            );
            service.Attach();
            _bridge = bridge;
            _service = service;
            UiExtension.Use(service);
            context.Logger.LogInformation("The UI adapter is ready.");
        }
        catch (Exception exception)
        {
            context.Logger.LogError(exception, "The UI adapter could not be installed.");
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _service?.Stop();
        _service = null;
        _bridge?.Release();
        _bridge = null;
        return ValueTask.CompletedTask;
    }
}
