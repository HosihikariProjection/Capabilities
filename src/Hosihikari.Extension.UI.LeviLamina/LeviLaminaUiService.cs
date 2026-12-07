using System.Runtime.CompilerServices;
using Hosihikari.Binding;
using Hosihikari.Binding.LeviLamina;
using Hosihikari.Extension.Abstractions;
using InteropPlayer = Hosihikari.Binding.LeviLamina.Interop.Player;
using InteropServerPlayer = Hosihikari.Binding.LeviLamina.Interop.ServerPlayer;

namespace Hosihikari.Extension.UI.LeviLamina;

/// <summary>The UI capability over LeviLamina's simple forms.</summary>
/// <remarks>
/// The carrier serializes the form and registers its handler before the packet is sent, so the
/// adapter disposes its copy right after handing it over; the click or close arrives later
/// through the same handler and never touches this instance again.
/// </remarks>
public sealed class LeviLaminaUiService : IUiService
{
    /// <inheritdoc/>
    public bool IsAvailable => true;

    /// <inheritdoc/>
    public void ShowActionForm(
        IPlayerView player,
        ActionFormDefinition form,
        Action<ActionFormResponse>? onSubmit = null,
        Action? onClose = null
    )
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(form);

        var native = player.NativeView switch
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

        var scope = BindingScope.For(typeof(LeviLaminaUiService).Assembly);
        using var nativeForm = new ActionForm(scope, form.Title, form.Content);
        foreach (var button in form.Buttons)
        {
            nativeForm.AddButton(button.Text, button.Icon);
        }

        nativeForm.Show(
            native,
            onSubmit is null ? null : index => onSubmit(new ActionFormResponse(index)),
            onClose is null ? null : _ => onClose()
        );
    }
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
