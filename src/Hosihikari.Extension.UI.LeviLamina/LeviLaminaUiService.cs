using System.Runtime.CompilerServices;
using Hosihikari.Binding;
using Hosihikari.Binding.LeviLamina;
using Hosihikari.Extension.Abstractions;
using ContractMessageButton = Hosihikari.Extension.UI.MessageFormButton;
using ContractModalButton = Hosihikari.Extension.UI.ModalFormSelectedButton;
using InteropPlayer = Hosihikari.Binding.LeviLamina.Interop.Player;
using InteropServerPlayer = Hosihikari.Binding.LeviLamina.Interop.ServerPlayer;

namespace Hosihikari.Extension.UI.LeviLamina;

/// <summary>The UI capability over LeviLamina's simple and modal forms.</summary>
/// <remarks>
/// The carrier serializes the form and registers its handler before the packet is sent, so the
/// adapter hands the native form to the returned session, which owns it until the response.
/// Every kind is updatable here; <see cref="LeviLaminaFormHandle"/> forwards that to the session.
/// </remarks>
public sealed class LeviLaminaUiService : IUiService
{
    /// <inheritdoc/>
    public bool IsAvailable => true;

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

        var scope = BindingScope.For(typeof(LeviLaminaUiService).Assembly);
        // The session owns the native form from Show on; disposing the caller's copy here would kill updates.
        var nativeForm = new ActionForm(scope, form.Title, form.Content);
        foreach (var element in form.Elements)
        {
            switch (element)
            {
                case ActionButtonDefinition button:
                    nativeForm.AddButton(button.Text, button.Icon);
                    break;
                case ActionFormHeaderDefinition header:
                    nativeForm.AddHeader(header.Text);
                    break;
                case ActionFormLabelDefinition label:
                    nativeForm.AddLabel(label.Text);
                    break;
                case ActionFormDividerDefinition:
                    nativeForm.AddDivider();
                    break;
                default:
                    throw new ArgumentException(
                        $"Unknown element type {element.GetType().Name}.",
                        nameof(form)
                    );
            }
        }

        var session = nativeForm.Show(
            native,
            onSubmit is null ? null : index => onSubmit(new ActionFormResponse(index)),
            onClose is null ? null : _ => onClose()
        );
        return new LeviLaminaFormHandle(session);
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

        var scope = BindingScope.For(typeof(LeviLaminaUiService).Assembly);
        var nativeForm = new MessageForm(
            scope,
            form.Title,
            form.Content,
            form.Button1Text,
            form.Button2Text
        );
        var session = nativeForm.Show(
            native,
            onSubmit is null
                ? null
                : button => onSubmit(new MessageFormResponse((ContractMessageButton)button)),
            form.OnClose is null ? null : _ => form.OnClose()
        );
        return new LeviLaminaFormHandle(session);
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

        var scope = BindingScope.For(typeof(LeviLaminaUiService).Assembly);
        var nativeForm = new ModalForm(
            scope,
            form.Title,
            form.Content,
            form.UpperButtonText,
            form.LowerButtonText
        );
        var session = nativeForm.Show(
            native,
            onSubmit is null
                ? null
                : button => onSubmit(new ModalFormResponse((ContractModalButton)button)),
            form.OnClose is null ? null : _ => form.OnClose()
        );
        return new LeviLaminaFormHandle(session);
    }

    private static InteropPlayer ResolvePlayer(IPlayerView player) =>
        player.NativeView switch
        {
            InteropPlayer direct => direct,
            InteropServerPlayer borrowed =>
                borrowed.AsPlayer()
                ?? throw new ArgumentException(
                    "The player view no longer resolves to a player.",
                    nameof(player)
                ),
            _ => throw new ArgumentException(
                "The player view was not created by the LeviLamina adapter.",
                nameof(player)
            ),
        };
}

/// <summary>A shown form; the session owns the native form until the answer.</summary>
internal sealed class LeviLaminaFormHandle(FormSession session) : IFormHandle
{
    /// <inheritdoc/>
    public bool IsLive => session.IsLive;

    /// <inheritdoc/>
    public bool SupportsUpdate => session.SupportsUpdate;

    /// <inheritdoc/>
    public bool TryUpdate(string? content = null, string? title = null) =>
        session.TryUpdate(content, title);

    /// <inheritdoc/>
    public void Dispose() => session.Dispose();
}

internal static class Registration
{
    /// <summary>Registers the adapter for hosts that run module initializers.</summary>
    /// <remarks>
    /// <see cref="UiServiceComponent"/> registers it as well, because the non-firing case cannot
    /// be ruled out per host. <c>Use</c> is idempotent, so both paths are safe together.
    /// </remarks>
    [ModuleInitializer]
    internal static void Initialize() => UiExtension.Use(new LeviLaminaUiService());
}
