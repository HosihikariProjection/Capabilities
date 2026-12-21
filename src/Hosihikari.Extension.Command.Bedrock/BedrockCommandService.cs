using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Hosihikari.Extension.Abstractions;
using InteropActor = Hosihikari.Binding.Bedrock.Interop.Actor;
using InteropEntityContext = Hosihikari.Binding.Bedrock.Interop.EntityContext;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;

namespace Hosihikari.Extension.Command.Bedrock;

/// <summary>Registers commands through the shim's command director.</summary>
/// <remarks>
/// The engine has no reachable registry at component start: the shim's capture hook lands the
/// registry on the first vanilla command registration, on the server thread, and the flush runs
/// there too. Until it lands, registrations queue in order; a registry that never lands leaves
/// them queued without failing startup.
/// <para>
/// A name is taken for the process. Disposing a registration only drops the managed handler: the
/// native command stays and answers <c>&lt;name&gt;: unregistered</c>. The GCHandle is therefore
/// never freed, and re-registering the same name and argument shape replaces the handler.
/// </para>
/// <para>
/// Flags are validated but have no engine equivalent on this line
/// (<see cref="SupportedFlags"/> is <see cref="CommandFlag.None"/>), so they have no effect; the
/// permission level is projected one-to-one. Only the console of the dedicated server can hold a
/// level above <see cref="CommandPermission.Any"/>.
/// </para>
/// </remarks>
internal sealed unsafe class BedrockCommandService : ICommandService
{
    private readonly IDirector _director;
    private readonly Func<nint, IPlayerView?> _resolvePlayer;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private readonly List<Registration> _pending = [];
    private readonly Dictionary<string, Registration> _registrations = new(StringComparer.Ordinal);
    private nint _registry;
    private nint _captureHandle;

    public BedrockCommandService(
        IDirector director,
        Func<nint, IPlayerView?> resolvePlayer,
        Action<string> log
    )
    {
        _director = director;
        _resolvePlayer = resolvePlayer;
        _log = log;
    }

    public bool IsAvailable => true;

    public CommandFlag SupportedFlags => CommandFlag.None;

    /// <summary>Installs the capture callback; flushing happens from it.</summary>
    /// <exception cref="InvalidOperationException">The hook cannot be installed.</exception>
    public void Attach()
    {
        // Kept for the process: the hook may fire after this service is stopped.
        _captureHandle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        if (
            _director.Capture(
                (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&Capture,
                _captureHandle
            )
            != 0
        )
        {
            throw new InvalidOperationException(
                _director.LastError() ?? "The command registry hook could not be installed."
            );
        }
    }

    /// <summary>Marks every remaining registration dead and drops its handler.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            foreach (var registration in _registrations.Values)
            {
                registration.Dead = true;
                registration.Handler = null;
            }

            foreach (var registration in _pending)
            {
                registration.Dead = true;
                registration.Handler = null;
            }

            _registrations.Clear();
            _pending.Clear();
        }
    }

    public ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(handler);
        definition.Validate();
        ValidateArguments(definition);
        definition = Snapshot(definition);

        var name = definition.Name.ToLowerInvariant();
        var registration = new Registration(this, definition, name, handler);

        lock (_gate)
        {
            if (_registry == 0)
            {
                for (var index = _pending.Count - 1; index >= 0; --index)
                {
                    if (_pending[index].Name != name)
                    {
                        continue;
                    }

                    _pending[index].Dead = true;
                    _pending[index].Handler = null;
                    break;
                }

                _pending.Add(registration);
                _levels[name] = definition.Permission;
                return registration;
            }

            if (_registrations.TryGetValue(name, out var previous))
            {
                previous.Dead = true;
                previous.Handler = null;
            }
        }

        if (TryRegister(registration))
        {
            lock (_gate)
            {
                _registrations[name] = registration;
                _levels[name] = definition.Permission;
            }
        }
        return registration;
    }

    // The native command keeps its registration for the process, so Registration outlives the
    // plugin. Copy the arguments out of the caller's list: a collection expression can compile to
    // a type synthesized in the caller's load context, and retaining that through the registration
    // would pin the load context against unload. An array of the shared element type has no such owner.
    private static CommandDefinition Snapshot(CommandDefinition definition) =>
        definition with { Arguments = definition.Arguments.ToArray() };

    private static void ValidateArguments(CommandDefinition definition)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var optional = false;
        foreach (var argument in definition.Arguments)
        {
            if (argument.Kind == CommandArgumentKind.Message)
            {
                throw new NotSupportedException(
                    "The Bedrock carrier does not support the Message argument kind."
                );
            }

            if (string.IsNullOrWhiteSpace(argument.Name) || argument.Name.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException(
                    $"Command '{definition.Name}' has an argument without a usable name.",
                    nameof(definition)
                );
            }

            if (!seen.Add(argument.Name))
            {
                throw new ArgumentException(
                    $"Command '{definition.Name}' declares '{argument.Name}' twice.",
                    nameof(definition)
                );
            }

            if (!argument.Required)
            {
                optional = true;
            }
            else if (optional)
            {
                throw new ArgumentException(
                    $"Command '{definition.Name}' declares required '{argument.Name}' after an optional argument; optionals must be trailing.",
                    nameof(definition)
                );
            }
        }
    }

    /// <summary>Registers one command against the captured registry.</summary>
    /// <returns>Whether the registration succeeded.</returns>
    private bool TryRegister(Registration registration)
    {
        try
        {
            var registry = _registry;
            var definition = registration.Definition;
            var probe = _director.Probe(registry, registration.Name);
            if (probe < 0)
            {
                throw new InvalidOperationException(
                    _director.LastError() ?? "The command name could not be probed."
                );
            }

            if (probe == 2)
            {
                throw new InvalidOperationException(
                    $"The name '{registration.Name}' belongs to another plugin or a vanilla command."
                );
            }

            var optionalCount = definition.Arguments.Count(argument => !argument.Required);
            var result = _director.Register(
                registry,
                registration.Name,
                definition.Description,
                (int)definition.Permission,
                (ushort)definition.Flags,
                definition.Arguments,
                optionalCount,
                (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, nuint, void>)&DispatchEntry,
                registration.Handle
            );
            if (result < 0)
            {
                throw new InvalidOperationException(
                    _director.LastError() ?? "The command could not be registered."
                );
            }

            return true;
        }
        catch (Exception exception)
        {
            registration.Dead = true;
            registration.Handler = null;
            _log($"{registration.Name}: {exception.Message}");
            return false;
        }
    }

    /// <summary>Flushes the queue onto the freshly captured registry, in order.</summary>
    private void Captured(nint registry)
    {
        Registration[] pending;
        lock (_gate)
        {
            if (_registry != 0)
            {
                return;
            }

            _registry = registry;
            pending = [.. _pending];
            _pending.Clear();
            foreach (var registration in pending)
            {
                if (registration.Dead)
                {
                    continue;
                }

                _registrations[registration.Name] = registration;
                _levels[registration.Name] = registration.Definition.Permission;
            }
        }

        foreach (var registration in pending)
        {
            if (registration.Dead)
            {
                continue;
            }

            TryRegister(registration);
        }
    }

    internal void Forget(string name, Registration registration)
    {
        lock (_gate)
        {
            if (
                _registrations.TryGetValue(name, out var current)
                && ReferenceEquals(current, registration)
            )
            {
                _registrations.Remove(name);
                _levels.Remove(name);
            }
        }
    }

    private readonly Dictionary<string, CommandPermission> _levels = new(StringComparer.Ordinal);

    private CommandPermission? LevelOf(string name)
    {
        lock (_gate)
        {
            return _levels.TryGetValue(name, out var level) ? level : null;
        }
    }

    private void Dispatch(Registration registration, nint origin, nint output, nint args, nuint count)
    {
        var handler = registration.Handler;
        if (registration.Dead || handler is null)
        {
            _director.Error(output, $"{registration.Definition.Name}: unregistered");
            return;
        }

        try
        {
            var player = _director.SenderPlayer(origin);
            var sender = new BedrockCommandSender(
                _director.SenderName(origin),
                player != 0 ? _resolvePlayer(player) : null,
                player != 0,
                _director.SenderPermission(origin),
                LevelOf
            );
            var declared = registration.Definition.Arguments;
            var context = new CommandContext(
                sender,
                (name, kind) => Read(declared, args, count, name, kind),
                line => _director.Success(output, line)
            );
            handler(context);
        }
        catch (Exception exception)
        {
            // A managed exception cannot unwind into the engine; answer on the output instead.
            _director.Error(
                output,
                $"{registration.Definition.Name}: {exception.GetType().Name}: {exception.Message}"
            );
        }
    }

    private static object Read(
        IReadOnlyList<CommandArgument> declared,
        nint args,
        nuint count,
        string name,
        CommandArgumentKind? kind
    )
    {
        var index = -1;
        for (var candidate = 0; candidate < declared.Count; ++candidate)
        {
            if (string.Equals(declared[candidate].Name, name, StringComparison.Ordinal))
            {
                index = candidate;
                break;
            }
        }

        if (index < 0)
        {
            throw new InvalidOperationException($"The command has no argument '{name}'.");
        }

        var argument = declared[index];
        if (kind is { } expected && expected != argument.Kind)
        {
            throw new InvalidOperationException(
                $"Argument '{name}' is declared as {argument.Kind}, not {expected}."
            );
        }

        var view = ((ArgumentView*)args)[index];
        if (view.Present == 0)
        {
            throw new InvalidOperationException($"Argument '{name}' was not supplied.");
        }

        var text = view.Text.Size == 0
            ? ""
            : Encoding.UTF8.GetString((byte*)view.Text.Data, checked((int)view.Text.Size));
        return argument.Kind switch
        {
            CommandArgumentKind.Integer => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture),
            CommandArgumentKind.Float => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            CommandArgumentKind.Boolean => text is "true" or "1",
            CommandArgumentKind.String => text,
            _ => throw new InvalidOperationException($"Unknown argument kind {argument.Kind}."),
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ArgumentView
    {
        public NativeStringView Text;
        public byte Present;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Capture(nint registry, nint userData)
    {
        if (GCHandle.FromIntPtr(userData).Target is BedrockCommandService service)
        {
            service.Captured(registry);
        }
    }

    /// <summary>The invoke pointer the engine calls per dispatch.</summary>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void DispatchEntry(nint userData, nint origin, nint output, nint command, nint args, nuint count)
    {
        if (GCHandle.FromIntPtr(userData).Target is Registration registration)
        {
            registration.Service.Dispatch(registration, origin, output, args, count);
        }
    }

    internal sealed class Registration : ICommandRegistration
    {
        public Registration(
            BedrockCommandService service,
            CommandDefinition definition,
            string name,
            Action<CommandContext> handler
        )
        {
            Service = service;
            Definition = definition;
            Name = name;
            Handler = handler;
            // `this`, not the definition: the trampoline unboxes the registration to reach the
            // handler, and anything else would return silently.
            Handle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        }

        public BedrockCommandService Service { get; }

        public string Name { get; }

        /// <summary>Set once disposed; the dispatch answers the tombstone instead.</summary>
        internal volatile bool Dead;

        internal CommandDefinition Definition { get; }

        internal volatile Action<CommandContext>? Handler;

        internal nint Handle { get; }

        public void Dispose()
        {
            Dead = true;
            Handler = null;
            Service.Forget(Name, this);
        }
    }
}
