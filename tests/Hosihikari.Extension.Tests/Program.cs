using Hosihikari.Extension.Abstractions;
using Hosihikari.Extension.Async;
using Hosihikari.Extension.Command;
using Hosihikari.Extension.Event;
using Hosihikari.Extension.Hook;
using Hosihikari.Extension.UI;

var failures = 0;

void Check(string name, bool condition)
{
    if (condition)
    {
        return;
    }

    failures++;
    Console.Error.WriteLine($"FAIL {name}");
}

bool Throws<T>(Action action)
    where T : Exception
{
    try
    {
        action();
        return false;
    }
    catch (T)
    {
        return true;
    }
    catch
    {
        return false;
    }
}

// Availability starts off in a process that carries no adapter.
Check("event starts unavailable", !EventExtension.IsAvailable);
Check("async starts unavailable", !AsyncExtension.IsAvailable);
Check("hook starts unavailable", !HookExtension.IsAvailable);
Check("ui starts unavailable", !UiExtension.IsAvailable);
Check("command starts unavailable", !CommandExtension.IsAvailable);

// The unavailable path is loud and names the capability.
Check(
    "async service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = AsyncExtension.Service)
);
Check(
    "async post throws",
    Throws<CarrierCapabilityUnavailableException>(() => AsyncExtension.Post(() => { }))
);
Check(
    "async run throws",
    Throws<CarrierCapabilityUnavailableException>(() => AsyncExtension.RunAsync(() => { }))
);
Check(
    "hook service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = HookExtension.Service)
);
Check(
    "hook attach throws",
    Throws<CarrierCapabilityUnavailableException>(() => HookExtension.Attach(0x1000, 0x2000))
);
Check(
    "ui service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = UiExtension.Service)
);
Check(
    "ui show throws",
    Throws<CarrierCapabilityUnavailableException>(() =>
        UiExtension.ShowActionForm(new FakePlayer(), new ActionFormDefinition("t", "c", []))
    )
);
Check(
    "command service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = CommandExtension.Service)
);
Check(
    "command register throws",
    Throws<CarrierCapabilityUnavailableException>(() =>
        CommandExtension.Register(new CommandDefinition("probe", "d"), _ => { })
    )
);

// The same exception type is what a carrier that lacks a named capability reports.
var unavailable = new CarrierCapabilityUnavailableException("Command", "Endstone");
Check("exception is a NotSupportedException", unavailable is NotSupportedException);
Check("exception keeps the capability", unavailable.Capability == "Command");
Check("exception keeps the carrier", unavailable.Carrier == "Endstone");
Check(
    "exception names both",
    unavailable.Message.Contains("Command") && unavailable.Message.Contains("Endstone")
);

// Event shapes: cancellation and the writable chat message are the plugin-facing contract.
var chat = new PlayerChatEvent(new FakePlayer(), "hello");
Check("chat keeps its message", chat.Message == "hello");
Check("chat starts uncancelled", !chat.IsCancelled);
chat.Message = "edited";
Check("chat message is writable", chat.Message == "edited");
chat.Cancel();
Check("chat cancels", chat.IsCancelled);
Check("chat rejects a null message", Throws<ArgumentNullException>(() => chat.Message = null!));
Check(
    "chat rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerChatEvent(null!, "m"))
);
Check(
    "chat rejects a null initial message",
    Throws<ArgumentNullException>(() => new PlayerChatEvent(new FakePlayer(), null!))
);
Check(
    "join rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerJoinEvent(null!))
);
Check(
    "leave rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerLeaveEvent(null!))
);
Check("join keeps its player", new PlayerJoinEvent(new FakePlayer()).Player.Name == "Steve");

// The carrier marks the event capability available once its listeners are attached.
EventExtension.MarkAvailable();
Check("event is available after the mark", EventExtension.IsAvailable);

// Async: the adapter's service becomes the entry point's target.
var async = new FakeAsyncService();
AsyncExtension.Use(async);
Check("async is available after Use", AsyncExtension.IsAvailable);
Check("async service is the registered one", ReferenceEquals(AsyncExtension.Service, async));

var posted = 0;
AsyncExtension.Post(() => posted++);
Check("post reaches the service", posted == 1);

var fault = AsyncExtension.RunAsync(() => throw new InvalidOperationException("boom"));
Check(
    "run surfaces the work's exception",
    fault.IsFaulted && fault.Exception!.InnerException!.Message == "boom"
);

// The awaitable always yields and posts its continuation to the server thread.
var awaiter = AsyncExtension.SwitchToServerThread().GetAwaiter();
Check("awaitable always yields", !awaiter.IsCompleted);
awaiter.OnCompleted(() => posted += 10);
Check("awaitable posts the continuation", async.PostCount == 3 && posted == 11);

var resumed = false;
await AsyncExtension.SwitchToServerThread();
resumed = true;
Check("await resumes through the service", resumed && async.PostCount == 4);

// Hook: the adapter's service receives the raw addresses and the options.
var hooks = new FakeHookService();
HookExtension.Use(hooks);
Check("hook is available after Use", HookExtension.IsAvailable);
var hook = HookExtension.Attach(0x1000, 0x2000, HookPriority.High, suspendThreads: false);
Check("hook forwards the target", hooks.Target == 0x1000);
Check("hook forwards the detour", hooks.Detour == 0x2000);
Check("hook forwards the priority", hooks.Priority == HookPriority.High);
Check("hook forwards thread suspension", !hooks.SuspendThreads);
Check("hook returns the installed hook", hook.IsInstalled && hook.Target == 0x1000);
hook.Dispose();
Check("disposing uninstalls", !hook.IsInstalled);

// UI: the form definition and both callbacks reach the adapter unchanged, and the handle comes
// back. Buttons are elements; the mixed ctor keeps every element in order.
var ui = new FakeUiService();
UiExtension.Use(ui);
Check("ui is available after Use", UiExtension.IsAvailable);
ActionFormElementDefinition promoted = new ActionButtonDefinition("B");
Check("a button is an element", promoted is ActionButtonDefinition { Text: "B" });
var mixed = new ActionFormDefinition(
    "Mixed",
    "Body",
    (IReadOnlyList<ActionFormElementDefinition>)
        [
            new ActionFormHeaderDefinition("Head"),
            new ActionFormLabelDefinition("Label"),
            new ActionFormDividerDefinition(),
            new ActionButtonDefinition("One"),
        ]
);
Check(
    "the element ctor keeps order and kinds",
    mixed.Elements is
        [ActionFormHeaderDefinition, ActionFormLabelDefinition, ActionFormDividerDefinition, ActionButtonDefinition]
        && mixed.Elements[0] is ActionFormHeaderDefinition { Text: "Head" }
);
var form = new ActionFormDefinition(
    "Pick",
    "Choose one",
    [new ActionButtonDefinition("One"), new ActionButtonDefinition("Two", "textures/items/apple")]
);
Check("the buttons ctor fills the element list", form.Elements.Count == 2);
ActionFormResponse? chosen = null;
var closed = false;
var player = new FakePlayer();
var handle = UiExtension.ShowActionForm(player, form, response => chosen = response, () => closed = true);
Check("ui forwards the player", ReferenceEquals(ui.Player, player));
Check("ui forwards the form", ReferenceEquals(ui.Form, form));
Check("ui returns the handle", ReferenceEquals(handle, ui.Handle));
Check("a fresh handle is live and updatable", handle.IsLive && handle.SupportsUpdate);

// The update call reaches the handle with both new values, and its answer is the handle's.
Check("update is forwarded", handle.TryUpdate("fresh", "New title"));
Check("update forwards the content", ui.UpdatedContent == "fresh");
Check("update forwards the title", ui.UpdatedTitle == "New title");
ui.UpdatesAccepted = false;
Check("a refused update answers false", !handle.TryUpdate());

ui.Submit!.Invoke(new ActionFormResponse(1));
ui.Close!.Invoke();
Check("ui forwards the submit callback", chosen is { ButtonIndex: 1 });
Check("ui forwards the close callback", closed);

// Message and modal forms: definitions, callbacks and close handlers travel the same way.
MessageFormResponse? messageChosen = null;
var messageClosed = false;
var message = new MessageFormDefinition("Ask", "Body", "Yes", "No", () => messageClosed = true);
var messageHandle = UiExtension.ShowMessageForm(
    player,
    message,
    response => messageChosen = response
);
Check("ui forwards the message form", ReferenceEquals(ui.MessageForm, message));
ui.MessageSubmit!.Invoke(new MessageFormResponse(MessageFormButton.Button2));
Check("ui forwards the message callback", messageChosen is { Button: MessageFormButton.Button2 });
Check(
    "the message enum matches the wire ordinals",
    (int)MessageFormButton.Button1 == 0 && (int)MessageFormButton.Button2 == 1
);

ModalFormResponse? modalChosen = null;
var modalClosed = false;
var modal = new ModalFormDefinition("Sure", "Body", "Confirm", "Decline", () => modalClosed = true);
var modalHandle = UiExtension.ShowModalForm(player, modal, response => modalChosen = response);
Check("ui forwards the modal form", ReferenceEquals(ui.ModalForm, modal));
ui.ModalSubmit!.Invoke(new ModalFormResponse(ModalFormSelectedButton.Upper));
Check("ui forwards the modal callback", modalChosen is { Button: ModalFormSelectedButton.Upper });
Check(
    "the modal enum keeps Lower first",
    (int)ModalFormSelectedButton.Lower == 0 && (int)ModalFormSelectedButton.Upper == 1
);

// The adapters invoke the close handler carried on the definition, not a second parameter.
message.OnClose!.Invoke();
modal.OnClose!.Invoke();
Check("the message close handler travels", messageClosed);
Check("the modal close handler travels", modalClosed);

// Disposing a handle reaches the adapter's handle and kills it; the modal handle was untouched.
messageHandle.Dispose();
Check("dispose reaches the handle", ui.Handles[^2].Disposed && !ui.Handles[^2].IsLive);
Check("another handle stays live", modalHandle.IsLive && !ui.Handles[^1].Disposed);

// Command: the definition and the handler reach the adapter unchanged, and the context reads
// its arguments back with the declared kinds. The definition carries flags, and the second
// invocation is a player sender: the handler must see the player and the omitted optional must
// throw rather than yield a quiet default.
Check(
    "flag bits keep their engine values",
    (ushort)CommandFlag.NotCheat == 128 && (ushort)CommandFlag.ExecuteDisallowed == 32
);
Check(
    "the alias flags are unions",
    CommandFlag.Hidden == (CommandFlag.HiddenFromCommandBlockOrigin | CommandFlag.HiddenFromPlayerOrigin)
        && CommandFlag.Removed == (CommandFlag.Hidden | CommandFlag.HiddenFromAutomationOrigin)
);
Check("the internal level keeps its engine value", (byte)CommandPermission.Internal == 5);
Check(
    "an unknown permission level is rejected",
    Throws<ArgumentOutOfRangeException>(() =>
        new CommandDefinition("probe", "d", (CommandPermission)99).Validate()
    )
);
Check(
    "an unknown flag bit is rejected",
    Throws<ArgumentOutOfRangeException>(() =>
        new CommandDefinition("probe", "d", Flags: (CommandFlag)1024).Validate()
    )
);
Check(
    "an empty name is rejected",
    Throws<ArgumentException>(() => new CommandDefinition(" ", "d").Validate())
);

var commands = new FakeCommandService();
CommandExtension.Use(commands);
Check("command is available after Use", CommandExtension.IsAvailable);
var definition = new CommandDefinition(
    "probe",
    "does nothing",
    CommandPermission.Admin,
    [
        new CommandArgument("count", CommandArgumentKind.Integer),
        new CommandArgument("ratio", CommandArgumentKind.Float),
        new CommandArgument("force", CommandArgumentKind.Boolean),
        new CommandArgument("word", CommandArgumentKind.String, false),
    ],
    CommandFlag.NotCheat | CommandFlag.ExecuteDisallowed
);
Check("a valid definition validates", !Throws<Exception>(() => definition.Validate()));
var ran = 0;
IPlayerView? seenPlayer = null;
var registration = CommandExtension.Register(definition, context =>
{
    ran++;
    seenPlayer = context.Sender.Player;
    Check("context reads an integer argument", context.GetInt("count") == 7);
    Check("context reads a float argument", context.GetFloat("ratio") == 1.5f);
    Check("context reads a boolean argument", context.GetBool("force"));
    Check("context rejects the wrong kind", Throws<InvalidOperationException>(() => context.GetInt("word")));
    if (context.Sender.Player is null)
    {
        Check("context forwards the console sender", context.Sender.Name == "Console");
        Check("context reads a string argument", context.GetString("word") == "text");
    }
    else
    {
        Check("context forwards the player sender", context.Sender.Player.Name == "Steve");
        Check(
            "an omitted optional throws",
            Throws<InvalidOperationException>(() => context.GetString("word"))
        );
    }
    context.Reply("done");
});
Check("command forwards the definition", ReferenceEquals(commands.Definition, definition));
Check(
    "command forwards the definition flags",
    commands.Definition!.Flags == (CommandFlag.NotCheat | CommandFlag.ExecuteDisallowed)
);
Check("command returns the registration", registration.Name == "probe");
commands.Invoke!.Invoke(
    new CommandContext(
        new FakeSender(),
        (name, kind) =>
            name switch
            {
                "count" => 7,
                "ratio" => 1.5f,
                "force" => true,
                "word" => "text",
                _ => null,
            },
        line => Check("reply reaches the sender", line == "done")
    )
);
Check("the console sender carries no player", seenPlayer is null);
commands.Invoke!.Invoke(
    new CommandContext(
        new FakeSender(new FakePlayer()),
        (name, kind) =>
            name switch
            {
                "count" => 7,
                "ratio" => 1.5f,
                "force" => true,
                _ => null,
            },
        line => Check("the player reply reaches the sender", line == "done")
    )
);
Check("the player sender carries the player", seenPlayer is { Name: "Steve" });
Check("command forwards the handler twice", ran == 2);
registration.Dispose();
Check("disposing the registration reaches the adapter", commands.Disposed);
Check("disposing twice is harmless", !Throws<Exception>(() => registration.Dispose()));

Console.WriteLine(failures == 0 ? "OK" : $"{failures} failure(s)");
return failures == 0 ? 0 : 1;

sealed class FakePlayer : IPlayerView
{
    public string Name => "Steve";

    public string Xuid => "";

    public object? NativeView => null;
}

sealed class FakeAsyncService : IAsyncService
{
    public int PostCount { get; private set; }

    public bool IsAvailable => true;

    public bool HasSynchronizationContext => false;

    public void Post(Action work)
    {
        PostCount++;
        work();
    }

    public Task RunAsync(Action work)
    {
        PostCount++;
        try
        {
            work();
            return Task.CompletedTask;
        }
        catch (Exception exception)
        {
            return Task.FromException(exception);
        }
    }
}

sealed class FakeHookService : IHookService
{
    public nint Target { get; private set; }

    public nint Detour { get; private set; }

    public HookPriority Priority { get; private set; }

    public bool SuspendThreads { get; private set; }

    public bool IsAvailable => true;

    public IHook Attach(
        nint target,
        nint detour,
        HookPriority priority = HookPriority.Normal,
        bool suspendThreads = true
    )
    {
        Target = target;
        Detour = detour;
        Priority = priority;
        SuspendThreads = suspendThreads;
        return new FakeHook(target);
    }
}

sealed class FakeHook(nint target) : IHook
{
    public nint Target { get; } = target;

    public nint Detour => 0;

    public nint Original => 0;

    public bool IsInstalled { get; private set; } = true;

    public void Dispose() => IsInstalled = false;
}

sealed class FakeUiService : IUiService
{
    public IPlayerView? Player { get; private set; }

    public ActionFormDefinition? Form { get; private set; }

    public MessageFormDefinition? MessageForm { get; private set; }

    public ModalFormDefinition? ModalForm { get; private set; }

    public Action<ActionFormResponse>? Submit { get; private set; }

    public Action<MessageFormResponse>? MessageSubmit { get; private set; }

    public Action<ModalFormResponse>? ModalSubmit { get; private set; }

    public Action? Close { get; private set; }

    public List<FakeFormHandle> Handles { get; } = [];

    public FakeFormHandle Handle => Handles[^1];

    public bool UpdatesAccepted { get; set; } = true;

    public string? UpdatedContent { get; private set; }

    public string? UpdatedTitle { get; private set; }

    public bool IsAvailable => true;

    public IFormHandle ShowActionForm(
        IPlayerView player,
        ActionFormDefinition form,
        Action<ActionFormResponse>? onSubmit = null,
        Action? onClose = null
    )
    {
        Player = player;
        Form = form;
        Submit = onSubmit;
        Close = onClose;
        Handles.Add(new FakeFormHandle(this));
        return Handle;
    }

    public IFormHandle ShowMessageForm(
        IPlayerView player,
        MessageFormDefinition form,
        Action<MessageFormResponse>? onSubmit = null
    )
    {
        Player = player;
        MessageForm = form;
        MessageSubmit = onSubmit;
        Handles.Add(new FakeFormHandle(this));
        return Handle;
    }

    public IFormHandle ShowModalForm(
        IPlayerView player,
        ModalFormDefinition form,
        Action<ModalFormResponse>? onSubmit = null
    )
    {
        Player = player;
        ModalForm = form;
        ModalSubmit = onSubmit;
        Handles.Add(new FakeFormHandle(this));
        return Handle;
    }

    public sealed class FakeFormHandle(FakeUiService owner) : IFormHandle
    {
        public bool IsLive { get; private set; } = true;

        public bool SupportsUpdate => true;

        public bool Disposed { get; private set; }

        public bool TryUpdate(string? content = null, string? title = null)
        {
            if (!IsLive || !owner.UpdatesAccepted)
            {
                return false;
            }

            owner.UpdatedContent = content;
            owner.UpdatedTitle = title;
            return true;
        }

        public void Dispose()
        {
            Disposed = true;
            IsLive = false;
        }
    }
}

sealed class FakeCommandService : ICommandService
{
    public CommandDefinition? Definition { get; private set; }

    public Action<CommandContext>? Invoke { get; private set; }

    public bool Disposed { get; private set; }

    public bool IsAvailable => true;

    public ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler)
    {
        Definition = definition;
        Invoke = handler;
        return new Registration(this, definition.Name);
    }

    private sealed class Registration(FakeCommandService owner, string name) : ICommandRegistration
    {
        public string Name => name;

        public void Dispose() => owner.Disposed = true;
    }
}

sealed class FakeSender(IPlayerView? player = null) : ICommandSender
{
    public string Name => player?.Name ?? "Console";

    public IPlayerView? Player => player;
}
