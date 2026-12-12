using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hosihikari.Extension.Abstractions;
using ContractMessageButton = Hosihikari.Extension.UI.MessageFormButton;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;

namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>The UI capability over the self-hosted response hook.</summary>
/// <remarks>
/// The send side needs no native adapter: the request is a projected packet. The response hook
/// delivers every response to one callback with the form id, so this service owns the id map,
/// marks the handle dead and removes the entry before a user callback runs, and only then
/// dispatches. Responses for unknown ids (a form from before a stop, another provider's id) are
/// ignored. Action submits report the wire element ordinal; the map from the payload builder
/// turns that into a button ordinal and drops a landing on decoration.
/// <para>
/// The self-hosted carrier keeps no form-side state to update, so no kind supports updates and
/// the handle only tracks liveness. Form requests are written to the connection immediately; a
/// form nobody answers keeps its callback state until process end (the carrier has no
/// player-leave cleanup).
/// </para>
/// </remarks>
internal sealed unsafe class BedrockUiService : IUiService
{
    private readonly IFormBridge _bridge;
    private readonly IFormTransport _transport;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private readonly Dictionary<uint, PendingForm> _pending = [];
    private uint _nextId;
    private nint _callbackHandle;

    internal BedrockUiService(IFormBridge bridge, IFormTransport transport, Action<string> log)
    {
        _bridge = bridge;
        _transport = transport;
        _log = log;
    }

    /// <inheritdoc/>
    public bool IsAvailable => true;

    /// <summary>Installs the response hook.</summary>
    /// <exception cref="InvalidOperationException">The hook cannot be installed.</exception>
    internal void Attach()
    {
        // Kept for the process: the hook may fire after this service is stopped.
        _callbackHandle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        if (
            _bridge.Attach(
                (nint)(delegate* unmanaged[Cdecl]<nint, NativeFormResponse*, void>)&OnResponse,
                _callbackHandle
            )
            != 0
        )
        {
            throw new InvalidOperationException(
                _bridge.LastError() ?? "The form response hook could not be installed."
            );
        }
    }

    /// <summary>Marks every shown form dead and drops the map.</summary>
    internal void Stop()
    {
        lock (_gate)
        {
            foreach (var form in _pending.Values)
            {
                form.Live = false;
            }

            _pending.Clear();
        }
    }

    /// <inheritdoc/>
    public IFormHandle ShowActionForm(
        IPlayerView player,
        ActionFormDefinition form,
        Action<ActionFormResponse>? onSubmit = null,
        Action? onClose = null
    )
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(form);
        var native = ResolvePlayer(player);
        var (json, elementToButton) = FormPayload.BuildAction(form);
        return ShowCore(
            native,
            json,
            new PendingForm
            {
                ElementToButton = elementToButton,
                ActionSubmit = onSubmit,
                Close = onClose,
            }
        );
    }

    /// <inheritdoc/>
    public IFormHandle ShowMessageForm(
        IPlayerView player,
        MessageFormDefinition form,
        Action<MessageFormResponse>? onSubmit = null
    )
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(form);
        var native = ResolvePlayer(player);
        return ShowCore(
            native,
            FormPayload.BuildMessage(form),
            new PendingForm { MessageSubmit = onSubmit, Close = form.OnClose }
        );
    }

    /// <inheritdoc/>
    public IFormHandle ShowModalForm(
        IPlayerView player,
        ModalFormDefinition form,
        Action<ModalFormResponse>? onSubmit = null
    )
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(form);
        var native = ResolvePlayer(player);
        return ShowCore(
            native,
            FormPayload.BuildModal(form),
            new PendingForm { ModalSubmit = onSubmit, Close = form.OnClose }
        );
    }

    private BedrockFormHandle ShowCore(nint player, string json, PendingForm form)
    {
        uint id;
        // Registered before the send: the transport may dispense a response synchronously.
        lock (_gate)
        {
            id = ++_nextId;
            if (id == 0)
            {
                id = ++_nextId;
            }

            _pending[id] = form;
        }

        try
        {
            _transport.Send(player, id, json);
        }
        catch
        {
            lock (_gate)
            {
                _pending.Remove(id);
            }

            form.Live = false;
            throw;
        }

        return new BedrockFormHandle(form);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnResponse(nint userData, NativeFormResponse* response)
    {
        try
        {
            ((BedrockUiService)GCHandle.FromIntPtr(userData).Target!).Dispatch(*response);
        }
        catch
        {
            // Nothing may escape the unmanaged boundary.
        }
    }

    /// <summary>Handles one response; the entry is removed and dead before callbacks run.</summary>
    internal void Dispatch(in NativeFormResponse response)
    {
        PendingForm? form;
        lock (_gate)
        {
            if (!_pending.Remove(response.FormId, out form))
            {
                return;
            }

            form.Live = false;
        }

        var value = response;
        Invoke(() =>
        {
            switch (value.Kind)
            {
                case FormResultKind.Close:
                    form.Close?.Invoke();
                    break;
                case FormResultKind.Choice:
                    // The wire boolean is the upper button; message forms call that Button1.
                    if (form.MessageSubmit is not null)
                    {
                        form.MessageSubmit(
                            new MessageFormResponse(
                                value.Choice == 1
                                    ? ContractMessageButton.Button1
                                    : ContractMessageButton.Button2
                            )
                        );
                    }
                    else
                    {
                        form.ModalSubmit?.Invoke(
                            new ModalFormResponse(
                                value.Choice == 1
                                    ? ModalFormSelectedButton.Upper
                                    : ModalFormSelectedButton.Lower
                            )
                        );
                    }

                    break;
                case FormResultKind.Index:
                    if (
                        form.ElementToButton is { } map
                        && value.Index < (ulong)map.Length
                        && map[(int)value.Index] >= 0
                    )
                    {
                        form.ActionSubmit?.Invoke(new ActionFormResponse(map[(int)value.Index]));
                    }

                    break;
                default:
                    form.Close?.Invoke();
                    break;
            }
        });
    }

    private void Invoke(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            _log($"A form callback threw: {exception}");
        }
    }

    private static nint ResolvePlayer(IPlayerView player) =>
        player.NativeView is InteropPlayer native
            ? native.Handle
            : throw new ArgumentException(
                "The player view was not resolved for the Bedrock carrier.",
                nameof(player)
            );
}

/// <summary>One shown form as the service tracks it.</summary>
internal sealed class PendingForm
{
    public volatile bool Live = true;

    public int[]? ElementToButton;

    public Action<ActionFormResponse>? ActionSubmit;

    public Action<MessageFormResponse>? MessageSubmit;

    public Action<ModalFormResponse>? ModalSubmit;

    public Action? Close;
}

/// <summary>A shown form; there is no update, so the handle only tracks liveness.</summary>
internal sealed class BedrockFormHandle(PendingForm form) : IFormHandle
{
    /// <inheritdoc/>
    public bool IsLive => form.Live;

    /// <inheritdoc/>
    public bool SupportsUpdate => false;

    /// <inheritdoc/>
    public bool TryUpdate(string? content = null, string? title = null) => false;

    /// <inheritdoc/>
    public void Dispose() => form.Live = false;
}

/// <summary>Registers the adapter for hosts that run module initializers.</summary>
internal static class Registration
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        try
        {
            var bridge = new BedrockBridge(BedrockBridge.DefaultPath);
            UiExtension.Use(new BedrockUiService(bridge, new NativeFormTransport(bridge), _ => { }));
        }
        catch
        {
            // The component retries with the same load and logs the failure.
        }
    }
}
