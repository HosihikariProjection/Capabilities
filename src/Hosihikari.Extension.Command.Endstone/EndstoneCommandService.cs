using System.Globalization;
using Hosihikari.Binding;
using Hosihikari.Binding.Endstone;
using InteropCommandMap = Hosihikari.Binding.Endstone.Interop.endstone.CommandMap;
using InteropNativeMethods = Hosihikari.Binding.Endstone.Interop.NativeMethods;
using IdiomaticCommand = Hosihikari.Binding.Endstone.Command;
using IdiomaticCommandExecutor = Hosihikari.Binding.Endstone.CommandExecutor;
using IdiomaticCommandSender = Hosihikari.Binding.Endstone.CommandSender;

namespace Hosihikari.Extension.Command.Endstone;

/// <summary>Registers commands through the carrier's command map.</summary>
/// <remarks>
/// A name is taken for the process. Disposing a registration only drops the managed handler: the
/// native command stays and answers <c>&lt;name&gt;: unregistered</c> while the owner plugin is
/// enabled. The executor and its callback state are therefore kept for the process.
/// <para>
/// Re-registering an existing name that this plugin owns replaces the executor (and so the
/// handler). Endstone fixes the usage shape when the command is first registered, so the
/// permission and the argument shape of the first registration stay in force; only the handler
/// follows the newest definition.
/// </para>
/// <para>
/// An unregistered permission node defaults to the engine's Operator level, which is exactly what
/// a non-<see cref="CommandPermission.Any"/> level should mean: the console and operators pass,
/// everyone else is refused. <see cref="CommandPermission.Any"/> sets no permission. Flags are
/// validated but have no Endstone equivalent (<see cref="SupportedFlags"/> is
/// <see cref="CommandFlag.None"/>), so they have no effect.
/// </para>
/// </remarks>
internal sealed class EndstoneCommandService : ICommandService
{
    private const string PermissionPrefix = "hosihikari.command.";

    private readonly Plugin _plugin;
    private readonly BindingScope _scope;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Registration> _registrations = new(StringComparer.Ordinal);
    private CommandMap? _map;

    public EndstoneCommandService(Plugin plugin, BindingScope scope)
    {
        _plugin = plugin;
        _scope = scope;
    }

    // The component starts while the Endstone server is still constructing itself (the plugin
    // loader runs from its constructor), so the server singleton does not exist yet. Resolve the
    // map at first use instead: registrations arrive from plugin enable hooks, which run after
    // the constructor returned and the singleton was published.
    private CommandMap Map =>
        _map ??= CommandMap.From(InteropCommandMap.Borrow(InteropNativeMethods.GetCommandMap()));

    public bool IsAvailable => true;

    public CommandFlag SupportedFlags => CommandFlag.None;

    public ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(handler);
        definition.Validate();
        ValidateArguments(definition);
        definition = Snapshot(definition);

        var name = definition.Name.ToLowerInvariant();
        lock (_gate)
        {
            var existing = Map.GetCommand(name);
            if (existing is not null)
            {
                return Replace(existing, definition, name, handler);
            }

            var registration = new Registration(this, definition, name, handler);
            try
            {
                Map.Register(
                    name,
                    definition.Description,
                    BuildUsages(name, definition),
                    BuildPermissions(name, definition),
                    _plugin,
                    registration.Executor
                );
            }
            catch
            {
                registration.Dead = true;
                registration.Handler = null;
                throw;
            }

            _registrations[name] = registration;
            return registration;
        }
    }

    private Registration Replace(
        IdiomaticCommand existing,
        CommandDefinition definition,
        string name,
        Action<CommandContext> handler
    )
    {
        try
        {
            var pluginCommand =
                existing.AsPluginCommand()
                ?? throw new InvalidOperationException(
                    $"The name '{name}' is taken by a command that is not a plugin command."
                );
            var owner =
                pluginCommand.Owner
                ?? throw new InvalidOperationException(
                    $"The name '{name}' belongs to a command without an owner."
                );
            if (owner.Handle != _plugin.Handle)
            {
                throw new InvalidOperationException(
                    $"The name '{name}' belongs to another plugin."
                );
            }

            var registration = new Registration(this, definition, name, handler);
            var previous = _registrations.Remove(name, out var old) ? old : null;
            if (previous is not null)
            {
                previous.Dead = true;
                previous.Handler = null;
            }

            pluginCommand.SetExecutor(registration.Executor);
            _registrations[name] = registration;
            return registration;
        }
        finally
        {
            existing.Dispose();
        }
    }

    // The native command keeps its executor for the process, so Registration outlives the plugin.
    // Copy the arguments out of the caller's list: a collection expression can compile to a type
    // synthesized in the caller's load context, and retaining that through the registration would
    // pin the load context against unload. An array of the shared element type has no such owner.
    private static CommandDefinition Snapshot(CommandDefinition definition) =>
        definition with { Arguments = definition.Arguments.ToArray() };

    internal static void ValidateArguments(CommandDefinition definition)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var optional = false;
        foreach (var argument in definition.Arguments)
        {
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

    internal static string[] BuildUsages(string name, CommandDefinition definition)
    {
        if (definition.Arguments.Count == 0)
        {
            return [];
        }

        // One cumulative usage: BDS selects an overload by its first parameter and does not
        // backtrack across separate usage lines, so a trailing optional belongs in the same
        // line, in brackets (the engine's own commands do the same: /ban <name: str> [reason]).
        var parts = new string[definition.Arguments.Count];
        for (var index = 0; index < parts.Length; index++)
        {
            var argument = definition.Arguments[index];
            var type = argument.Kind switch
            {
                CommandArgumentKind.Integer => "int",
                CommandArgumentKind.Boolean => "int",
                CommandArgumentKind.Float => "float",
                CommandArgumentKind.String => "string",
                CommandArgumentKind.Message => "message",
                _ => throw new InvalidOperationException($"Unknown argument kind {argument.Kind}."),
            };
            var token = $"{argument.Name}: {type}";
            parts[index] = argument.Required ? $"<{token}>" : $"[{token}]";
        }

        return [$"/{name} {string.Join(' ', parts)}"];
    }

    internal static string[] BuildPermissions(string name, CommandDefinition definition) =>
        definition.Permission == CommandPermission.Any ? [] : [PermissionPrefix + name];

    internal void Forget(string name, Registration registration)
    {
        lock (_gate)
        {
            if (_registrations.TryGetValue(name, out var current) && ReferenceEquals(current, registration))
            {
                _registrations.Remove(name);
            }
        }
    }

    /// <summary>Marks every remaining registration dead.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            foreach (var registration in _registrations.Values)
            {
                registration.Dead = true;
                registration.Handler = null;
            }

            _registrations.Clear();
        }
    }

    private void Dispatch(Registration registration, IdiomaticCommandSender sender, string[] args)
    {
        var handler = registration.Handler;
        if (registration.Dead || handler is null)
        {
            sender.SendMessage($"{registration.Name}: unregistered");
            return;
        }

        var actor = sender.AsActor();
        var player = actor?.AsPlayer(_scope) is { } nativePlayer
            ? new EndstonePlayerView(nativePlayer)
            : null;
        var declared = registration.Definition.Arguments;
        var context = new CommandContext(
            new EndstoneCommandSender(sender, actor, player),
            (name, kind) => Read(declared, args, name, kind),
            sender.SendMessage
        );
        handler(context);
    }

    private static object Read(
        IReadOnlyList<CommandArgument> declared,
        string[] args,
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

        if (index >= args.Length)
        {
            throw new InvalidOperationException($"Argument '{name}' was not supplied.");
        }

        var text = args[index];
        return argument.Kind switch
        {
            CommandArgumentKind.Integer => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture),
            CommandArgumentKind.Float => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            CommandArgumentKind.Boolean => text is "true" or "1",
            CommandArgumentKind.String => text,
            CommandArgumentKind.Message => text,
            _ => throw new InvalidOperationException($"Unknown argument kind {argument.Kind}."),
        };
    }

    internal sealed class Registration : ICommandRegistration
    {
        private readonly EndstoneCommandService _service;

        public Registration(
            EndstoneCommandService service,
            CommandDefinition definition,
            string name,
            Action<CommandContext> handler
        )
        {
            _service = service;
            Definition = definition;
            Name = name;
            Handler = handler;
            Executor = IdiomaticCommandExecutor.Create((sender, _, args) => service.Dispatch(this, sender, args));
        }

        public CommandDefinition Definition { get; }

        public string Name { get; }

        internal volatile Action<CommandContext>? Handler;

        public IdiomaticCommandExecutor Executor { get; }

        public bool Dead { get; set; }

        public void Dispose()
        {
            Dead = true;
            Handler = null;
            _service.Forget(Name, this);
        }
    }
}
