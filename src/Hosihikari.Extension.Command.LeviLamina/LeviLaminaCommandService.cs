using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hosihikari.Binding;
using Hosihikari.Binding.Abi;
using Hosihikari.Binding.LeviLamina;
using Hosihikari.Carrier;
using Hosihikari.Extension.Abstractions;
using Hosihikari.Extension.Command;
using InteropCommandFlag = Hosihikari.Binding.LeviLamina.Interop.CommandFlag;
using InteropCommandHandle = Hosihikari.Binding.LeviLamina.Interop.ll.command.CommandHandle;
using InteropCommandOrigin = Hosihikari.Binding.LeviLamina.Interop.CommandOrigin;
using InteropCommandOutput = Hosihikari.Binding.LeviLamina.Interop.CommandOutput;
using InteropCommandRegistrar = Hosihikari.Binding.LeviLamina.Interop.ll.command.CommandRegistrar;
using InteropKind = Hosihikari.Binding.LeviLamina.Interop.ll.command.ParamKind.Kind;
using InteropNativeMod = Hosihikari.Binding.LeviLamina.Interop.ll.mod.NativeMod;
using InteropRuntimeCommand = Hosihikari.Binding.LeviLamina.Interop.ll.command.RuntimeCommand;
using InteropRuntimeOverload = Hosihikari.Binding.LeviLamina.Interop.ll.command.RuntimeOverload;

namespace Hosihikari.Extension.Command.LeviLamina;

/// <summary>Registers commands with the loader's registrar.</summary>
/// <remarks>
/// Registration is a chain: the registrar hands out a handle per name, an overload is built on it
/// with one call per declared argument, and the overload takes the handler. A name is taken for
/// the life of the process — the registrar has no remove, and <c>clear()</c> is a stub — so
/// disposing a registration only drops the managed handler.
/// </remarks>
internal sealed unsafe class LeviLaminaCommandService : ICommandService
{
    private readonly BindingScope _scope;
    private readonly SharedHandle _mod;

    public LeviLaminaCommandService(BindingScope scope, SharedHandle mod)
    {
        _scope = scope;
        _mod = mod;
    }

    public bool IsAvailable => true;

    public ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(handler);
        if (string.IsNullOrWhiteSpace(definition.Name))
        {
            throw new ArgumentException("A command needs a name.", nameof(definition));
        }

        var registrar =
            InteropCommandRegistrar.getServerInstance()
            ?? throw new CarrierCapabilityUnavailableException("Command", "LeviLamina");

        // The flag is a real object and is dereferenced natively, so it has to outlive the call.
        using var flag = InteropCommandFlag.Create()!;
        flag.value = 0;

        var handle =
            registrar.getOrCreateCommand(
                definition.Name,
                definition.Description,
                (byte)definition.Permission,
                flag,
                _mod
            ) ?? throw new InvalidOperationException($"Could not create the command '{definition.Name}'.");

        var overload = handle.runtimeOverload(_mod)!;
        foreach (var argument in definition.Arguments)
        {
            var kind = (ulong)KindOf(argument.Kind);
            _ = argument.Required
                ? overload.required(argument.Name, kind)
                : overload.optional(argument.Name, kind);
        }

        var registration = new Registration(this, definition, handler, handle);
        overload.execute(
            (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&Trampoline.Invoke,
            GCHandle.ToIntPtr(registration.Handle),
            (nint)(delegate* unmanaged<nint, void>)&Trampoline.Release
        );

        _overloads[definition.Name] = overload;
        _scope.Track(registration);
        return registration;
    }

    private readonly Dictionary<string, InteropRuntimeOverload> _overloads = new(StringComparer.Ordinal);

    internal void Forget(string name)
    {
        // The overload is not disposed: the handle keeps what registration built, and the
        // registrar outlives every plugin, so dropping the managed reference is enough.
        _overloads.Remove(name);
    }

    private static InteropKind KindOf(CommandArgumentKind kind) =>
        kind switch
        {
            CommandArgumentKind.Integer => InteropKind.Int,
            CommandArgumentKind.Boolean => InteropKind.Bool,
            CommandArgumentKind.Float => InteropKind.Float,
            CommandArgumentKind.String => InteropKind.String,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown argument kind."),
        };

    private sealed class Registration(
        LeviLaminaCommandService service,
        CommandDefinition definition,
        Action<CommandContext> handler,
        InteropCommandHandle handle
    ) : ICommandRegistration
    {
        public GCHandle Handle { get; } = GCHandle.Alloc(definition);

        public string Name => definition.Name;

        internal CommandDefinition Definition => definition;

        internal Action<CommandContext> Handler => handler;

        public void Dispose()
        {
            service.Forget(definition.Name);
            if (Handle.IsAllocated)
            {
                Handle.Free();
            }
        }
    }

    private static unsafe class Trampoline
    {
        [UnmanagedCallersOnly]
        internal static void Invoke(nint userData, nint origin, nint output, nint command)
        {
            if (GCHandle.FromIntPtr(userData).Target is not Registration registration)
            {
                return;
            }

            var nativeOrigin = InteropCommandOrigin.Borrow(origin);
            var nativeOutput = InteropCommandOutput.Borrow(output);
            var nativeCommand = InteropRuntimeCommand.Borrow(command);
            var sender = new LeviLaminaCommandSender(nativeOrigin);
            var declared = registration.Definition.Arguments;

            var context = new CommandContext(
                sender,
                (name, kind) => Read(name, kind),
                line => nativeOutput.success(line, [])
            );

            registration.Handler(context);

            object? Read(string name, CommandArgumentKind? kind)
            {
                var argument =
                    declared.FirstOrDefault(candidate =>
                        string.Equals(candidate.Name, name, StringComparison.Ordinal)
                    ) ?? throw new InvalidOperationException($"The command has no argument '{name}'.");

                if (kind is { } expected && expected != argument.Kind)
                {
                    throw new InvalidOperationException(
                        $"Argument '{name}' is declared as {argument.Kind}, not {expected}."
                    );
                }

                using var storage =
                    nativeCommand.operator_index(name)
                    ?? throw new InvalidOperationException($"Argument '{name}' is missing.");

                return CommandArguments.Read(storage, argument.Kind, name)
                    ?? throw new InvalidOperationException($"Argument '{name}' was not supplied.");
            }
        }

        [UnmanagedCallersOnly]
        internal static void Release(nint userData)
        {
            // The handle is owned by the registration; a reload disposes it.
        }
    }
}
