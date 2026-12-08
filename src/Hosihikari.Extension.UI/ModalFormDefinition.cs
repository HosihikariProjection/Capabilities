namespace Hosihikari.Extension.UI;

/// <summary>A two-button modal form; the response is a boolean choice, and closing fires the close handler.</summary>
/// <param name="Title">The form title.</param>
/// <param name="Content">The body text.</param>
/// <param name="UpperButtonText">The label of the upper (confirming) button.</param>
/// <param name="LowerButtonText">The label of the lower (declining) button.</param>
/// <param name="OnClose">Called when the player closes the form without choosing.</param>
public sealed record ModalFormDefinition(
    string Title,
    string Content,
    string UpperButtonText,
    string LowerButtonText,
    Action? OnClose = null
);

/// <summary>Which modal-form button the player clicked.</summary>
/// <param name="Button">The clicked button.</param>
public readonly record struct ModalFormResponse(ModalFormSelectedButton Button);

/// <summary>A modal-form button.</summary>
/// <remarks>
/// The selected ordinals differ per carrier: LeviLamina submits a boolean whose <c>true</c> is
/// the upper button, while Endstone submits <c>0</c> for upper and <c>1</c> for lower — the
/// opposite of these values. Adapters translate; plugin authors read only the names.
/// </remarks>
public enum ModalFormSelectedButton
{
    /// <summary>The lower (declining) button.</summary>
    Lower = 0,

    /// <summary>The upper (confirming) button.</summary>
    Upper = 1,
}
