using Hosihikari;

namespace Hosihikari.Extension.UI.LeviLamina;

/// <summary>Installs the UI capability on the LeviLamina carrier.</summary>
/// <remarks>
/// The module initializer normally registers the service, but the loader's treatment of a shared
/// assembly's initializer is not a contract, so the carrier component registers it as well;
/// <c>Use</c> is idempotent. No enable gate: forms are only shown from a player interaction,
/// which cannot happen before the carrier is enabled.
/// </remarks>
public sealed class UiServiceComponent : ICarrierComponent
{
    private bool _registered;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!_registered)
        {
            UiExtension.Use(new LeviLaminaUiService());
            _registered = true;
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token) => ValueTask.CompletedTask;
}
