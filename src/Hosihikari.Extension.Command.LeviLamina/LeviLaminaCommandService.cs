using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hosihikari.Binding;
using Hosihikari.Binding.Abi;
using Hosihikari.Binding.LeviLamina;
using Hosihikari.Carrier;
using Hosihikari.Extension.Abstractions;
using Hosihikari.Extension.Command;
using InteropCommandFlag = Hosihikari.Binding.LeviLamina.Interop.CommandFlag;
using InteropCommandFlagValue = Hosihikari.Binding.LeviLamina.Interop.CommandFlagValue;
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
/// disposing a registration only drops the managed handler: the native command stays and answers
/// <c>&lt;name&gt;: unregistered</c>. The GCHandle is therefore never freed; one registration leaks
/// per registration by design. Re-registering the same name and argument shape replaces the
/// overload's factory (the native registrar matches on the parameter list), so a fresh handler
/// takes over; a different shape appends an overload whose trampoline finds the dead registration
/// and answers the tombstone.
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

    public CommandFlag SupportedFlags => CommandFlag.All;

    public ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(handler);
        definition.Validate();
        if (definition.Arguments.Any(argument => argument.Kind == CommandArgumentKind.Message))
        {
            throw new NotSupportedException(
                "The LeviLamina carrier does not support the Message argument kind."
            );
        }

        definition = Snapshot(definition);

        var registrar =
            InteropCommandRegistrar.getServerInstance()
            ?? throw new CarrierCapabilityUnavailableException("Command", "LeviLamina");

        // The flag is a real object and is dereferenced natively, so it has to outlive the call.
        using var flag = InteropCommandFlag.Create()!;
        flag.value = (ushort)MapFlags(definition.Flags);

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

        var registration = new Registration(this, definition, handler);
        try
        {
            overload.execute(
                (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&Trampoline.Invoke,
                GCHandle.ToIntPtr(registration.Handle),
                // No release callback: the handle is intentionally never freed (see the class
                // remarks). A callback here would be managed code invoked at mod teardown, after the
                // host may already have torn the runtime down.
                0
            );
        }
        catch
        {
            registration.Dead = true;
            registration.Handler = null;
            throw;
        }

        if (_registrations.Remove(definition.Name, out var previous))
        {
            previous.Dead = true;
            previous.Handler = null;
        }

        _registrations[definition.Name] = registration;
        _overloads[definition.Name] = overload;
        _levels[definition.Name] = definition.Permission;
        _scope.Track(registration);
        return registration;
    }

    private readonly Dictionary<string, Registration> _registrations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, InteropRuntimeOverload> _overloads = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CommandPermission> _levels = new(StringComparer.Ordinal);

    private CommandPermission? LevelOf(string name) =>
        _levels.TryGetValue(name, out var level) ? level : null;

    private void Forget(string name, Registration registration)
    {
        // The overload is not disposed: the handle keeps what registration built, and the
        // registrar outlives every plugin, so dropping the managed reference is enough.
        if (_registrations.TryGetValue(name, out var current) && ReferenceEquals(current, registration))
        {
            _registrations.Remove(name);
            _overloads.Remove(name);
            _levels.Remove(name);
        }
    }

    // The native command keeps its registration for the process, so Registration outlives the
    // plugin. Copy the arguments out of the caller's list: a collection expression can compile to
    // a type synthesized in the caller's load context, and retaining that through the registration
    // would pin the load context against unload. An array of the shared element type has no such owner.
    private static CommandDefinition Snapshot(CommandDefinition definition) =>
        definition with { Arguments = definition.Arguments.ToArray() };

    private static InteropKind KindOf(CommandArgumentKind kind) =>
        kind switch
        {
            CommandArgumentKind.Integer => InteropKind.Int,
            CommandArgumentKind.Boolean => InteropKind.Bool,
            CommandArgumentKind.Float => InteropKind.Float,
            CommandArgumentKind.String => InteropKind.String,
            CommandArgumentKind.Message => throw new NotSupportedException(
                "The LeviLamina carrier does not support the Message argument kind."
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown argument kind."),
        };

    private sealed class Registration : ICommandRegistration
    {
        private readonly LeviLaminaCommandService _service;

        public Registration(
            LeviLaminaCommandService service,
            CommandDefinition definition,
            Action<CommandContext> handler
        )
        {
            _service = service;
            Definition = definition;
            Handler = handler;
            // `this`, not the definition: the trampoline unboxes the registration to reach the
            // handler, and anything else would just return silently.
            Handle = GCHandle.Alloc(this);
        }

        public GCHandle Handle { get; }

        internal LeviLaminaCommandService Service => _service;

        /// <summary>Set once disposed; the trampoline answers the tombstone instead of dispatching.</summary>
        internal volatile bool Dead;

        public string Name => Definition.Name;

        internal CommandDefinition Definition { get; }

        internal volatile Action<CommandContext>? Handler;

        public void Dispose()
        {
            // Never frees the handle: the native command outlives it (see the class remarks), so a
            // later dispatch must still be able to resolve this instance and answer the tombstone.
            Dead = true;
            Handler = null;
            _service.Forget(Definition.Name, this);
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

            var handler = registration.Handler;
            if (registration.Dead || handler is null)
            {
                // The command cannot be removed natively, so a disposed registration answers
                // rather than dereferencing the freed handler.
                nativeOutput.error($"{registration.Definition.Name}: unregistered", []);
                return;
            }

            var sender = new LeviLaminaCommandSender(nativeOrigin, registration.Service.LevelOf);
            var declared = registration.Definition.Arguments;

            var context = new CommandContext(
                sender,
                (name, kind) => Read(name, kind),
                line => nativeOutput.success(line, [])
            );

            try
            {
                handler(context);
            }
            catch (Exception exception)
            {
                // A managed exception cannot unwind out of the reverse P/Invoke into the
                // loader's own catch(...) — it takes the process down — so it is caught here
                // and written to the output instead.
                nativeOutput.error(
                    $"{registration.Definition.Name}: {exception.GetType().Name}: {exception.Message}",
                    []
                );
            }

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
    }

    internal static InteropCommandFlagValue MapFlags(CommandFlag flags)
    {
        var mapped = InteropCommandFlagValue.None;
        if ((flags & CommandFlag.UsageTest) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.UsageTest;
        }

        if ((flags & CommandFlag.HiddenFromCommandBlockOrigin) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.HiddenFromCommandBlockOrigin;
        }

        if ((flags & CommandFlag.HiddenFromPlayerOrigin) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.HiddenFromPlayerOrigin;
        }

        if ((flags & CommandFlag.HiddenFromAutomationOrigin) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.HiddenFromAutomationOrigin;
        }

        if ((flags & CommandFlag.SyncLocal) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.SyncLocal;
        }

        if ((flags & CommandFlag.ExecuteDisallowed) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.ExecuteDisallowed;
        }

        if ((flags & CommandFlag.TypeMessage) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.TypeMessage;
        }

        if ((flags & CommandFlag.NotCheat) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.NotCheat;
        }

        if ((flags & CommandFlag.Async) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.Async;
        }

        if ((flags & CommandFlag.NoEditor) != CommandFlag.None)
        {
            mapped |= InteropCommandFlagValue.NoEditor;
        }

        return mapped;
    }
}
