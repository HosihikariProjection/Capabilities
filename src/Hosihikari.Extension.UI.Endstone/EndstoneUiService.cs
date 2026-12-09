using System.Runtime.CompilerServices;
using Hosihikari.Binding;
using Hosihikari.Binding.Endstone;
using Hosihikari.Extension.Abstractions;
using ContractMessageButton = Hosihikari.Extension.UI.MessageFormButton;

namespace Hosihikari.Extension.UI.Endstone;

/// <summary>The UI capability over Endstone's form classes.</summary>
/// <remarks>
/// The carrier copies a form when it is shown, so each adapter instance is disposed right after
/// the send and the handle only tracks liveness. The carrier's submit reports the clicked
/// <em>element</em> ordinal and its per-button callbacks mis-count once non-button elements
/// precede a button, so the adapter keeps an element-to-button map and dispatches through
/// <see cref="OwnedActionForm.SetOnSubmit"/>; a submit that lands elsewhere is dropped.
/// </remarks>
public sealed class EndstoneUiService : IUiService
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

        var scope = BindingScope.For(typeof(EndstoneUiService).Assembly);
        // Show disposes the caller's copy itself once the carrier has its own.
        var nativeForm = new OwnedActionForm(scope, form.Title, form.Content);
        var elementToButton = new List<int>(form.Elements.Count);
        var nextButton = 0;
        foreach (var element in form.Elements)
        {
            switch (element)
            {
                case ActionButtonDefinition button:
                    nativeForm.AddButton(button.Text, button.Icon);
                    elementToButton.Add(nextButton++);
                    break;
                case ActionFormHeaderDefinition header:
                    nativeForm.AddHeader(header.Text);
                    elementToButton.Add(-1);
                    break;
                case ActionFormLabelDefinition label:
                    nativeForm.AddLabel(label.Text);
                    elementToButton.Add(-1);
                    break;
                case ActionFormDividerDefinition:
                    nativeForm.AddDivider();
                    elementToButton.Add(-1);
                    break;
                default:
                    throw new ArgumentException(
                        $"Unknown element type {element.GetType().Name}.",
                        nameof(form)
                    );
            }
        }

        var map = elementToButton.ToArray();
        nativeForm.SetOnSubmit(element =>
        {
            if (element >= 0 && element < map.Length && map[element] >= 0)
            {
                onSubmit?.Invoke(new ActionFormResponse(map[element]));
            }
        });
        if (onClose is not null)
        {
            nativeForm.SetOnClose(_ => onClose());
        }

        return new EndstoneFormHandle(nativeForm.Show(native));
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

        var scope = BindingScope.For(typeof(EndstoneUiService).Assembly);
        var nativeForm = new OwnedMessageForm(
            scope,
            form.Title,
            form.Content,
            form.Button1Text,
            form.Button2Text
        );
        // The submit ordinal is the button ordinal here: 0 is button 1, 1 is button 2.
        nativeForm.SetOnSubmit(element =>
            onSubmit?.Invoke(new MessageFormResponse((ContractMessageButton)element))
        );
        if (form.OnClose is not null)
        {
            nativeForm.SetOnClose(_ => form.OnClose());
        }

        return new EndstoneFormHandle(nativeForm.Show(native));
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

        var scope = BindingScope.For(typeof(EndstoneUiService).Assembly);
        var nativeForm = new OwnedMessageForm(
            scope,
            form.Title,
            form.Content,
            form.UpperButtonText,
            form.LowerButtonText
        );
        // The submit ordinal is inverted against the contract enum: 0 is the upper button.
        nativeForm.SetOnSubmit(element =>
            onSubmit?.Invoke(
                new ModalFormResponse(
                    element == 0 ? ModalFormSelectedButton.Upper : ModalFormSelectedButton.Lower
                )
            )
        );
        if (form.OnClose is not null)
        {
            nativeForm.SetOnClose(_ => form.OnClose());
        }

        return new EndstoneFormHandle(nativeForm.Show(native));
    }

    private static Player ResolvePlayer(IPlayerView player)
    {
        if (player.NativeView is not Player native)
        {
            throw new ArgumentException(
                "The player view was not created by the Endstone adapter.",
                nameof(player)
            );
        }

        return native;
    }
}

/// <summary>A shown form; Endstone keeps no form-side state, so this is the session itself.</summary>
internal sealed class EndstoneFormHandle(FormSession session) : IFormHandle
{
    /// <inheritdoc/>
    public bool IsLive => session.IsLive;

    /// <inheritdoc/>
    public bool SupportsUpdate => false;

    /// <inheritdoc/>
    public bool TryUpdate(string? content = null, string? title = null) => false;

    /// <inheritdoc/>
    public void Dispose() => session.Dispose();
}

internal static class Registration
{
    /// <summary>
    /// Registers the adapter for hosts that run module initializers.
    /// </summary>
    /// <remarks>
    /// Endstone does not reach this: its assemblies are loaded by path into a component host
    /// that never touches a type, and loading an already-loaded assembly by name does not run
    /// the initializer either. <see cref="UiServiceComponent"/> does the registration there; the
    /// initializer stays for the hosts where it does fire, and <c>Use</c> is idempotent.
    /// </remarks>
    [ModuleInitializer]
    internal static void Initialize() => UiExtension.Use(new EndstoneUiService());
}
