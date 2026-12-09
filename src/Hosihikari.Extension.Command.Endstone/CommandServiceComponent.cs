using Hosihikari.Binding;
using Hosihikari.Binding.Endstone;
using Hosihikari.Carrier;
using Hosihikari.Carrier.Endstone;
using Hosihikari.Extension.Abstractions;
using InteropPlugin = Hosihikari.Binding.Endstone.Interop.endstone.Plugin;

namespace Hosihikari.Extension.Command.Endstone;

/// <summary>Installs the command capability on the Endstone carrier.</summary>
/// <remarks>
/// The server singleton is not available while this runs: the component starts during plugin
/// load, which Endstone performs from the server constructor. The service therefore resolves the
/// command map at first use (plugin enable hooks run after the constructor and can register
/// commands). Starting without a host handle is not an error: the component stays silent and
/// <see cref="CommandExtension.IsAvailable"/> keeps answering false.
/// </remarks>
public sealed class CommandServiceComponent : ICarrierComponent
{
    private EndstoneCommandService? _service;
    private BindingScope? _scope;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_service is not null)
        {
            throw new InvalidOperationException("The command service is already started.");
        }

        if (
            context.CarrierServices.GetService(typeof(ICarrierHost))
            is not ICarrierHost { Plugin: not 0 } host
        )
        {
            return ValueTask.CompletedTask;
        }

        var scope = BindingScope.For(typeof(CommandServiceComponent).Assembly);
        var plugin = Plugin.From(InteropPlugin.Borrow(host.Plugin), scope);
        _scope = scope;
        _service = new EndstoneCommandService(plugin, scope);
        CommandExtension.Use(_service);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _service?.Stop();
        _service = null;
        _scope = null;
        return ValueTask.CompletedTask;
    }
}
