using Hosihikari;
using Hosihikari.Binding;
using Hosihikari.Binding.Abi;
using Hosihikari.Binding.LeviLamina;
using Hosihikari.Carrier;
using Hosihikari.Extension.Abstractions;
using InteropNativeMod = Hosihikari.Binding.LeviLamina.Interop.ll.mod.NativeMod;

namespace Hosihikari.Extension.Command.LeviLamina;

/// <summary>Installs the command capability on the LeviLamina carrier.</summary>
/// <remarks>
/// The service needs the carrier mod: a command is registered against it, and `mod` is what ties
/// the registration to the loading mod's lifetime. The lookup goes through the module handle —
/// the registry is only written after the loader's load callback returns, and a component starts
/// inside that callback.
/// <para>
/// Starting without a host handle is not an error: the component stays silent and
/// <see cref="CommandExtension.IsAvailable"/> keeps answering false.
/// </para>
/// </remarks>
public sealed class CommandServiceComponent : ICarrierComponent
{
    private SharedHandle? _mod;
    private BindingScope? _scope;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_scope is not null)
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
        var mod =
            InteropNativeMod.current(host.Plugin)
            ?? throw new InvalidOperationException("The carrier mod could not be resolved.");
        _scope = scope;
        _mod = mod;

        CommandExtension.Use(new LeviLaminaCommandService(scope, mod));
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _mod?.Dispose();
        _mod = null;
        _scope = null;
        return ValueTask.CompletedTask;
    }
}
