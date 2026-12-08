namespace Hosihikari.Extension.UI;

/// <summary>A two-button message form; both buttons answer, and closing still fires the close handler.</summary>
/// <param name="Title">The form title.</param>
/// <param name="Content">The body text.</param>
/// <param name="Button1Text">The label of the upper button.</param>
/// <param name="Button2Text">The label of the lower button.</param>
/// <param name="OnClose">Called when the player closes the form without choosing.</param>
public sealed record MessageFormDefinition(
    string Title,
    string Content,
    string Button1Text,
    string Button2Text,
    Action? OnClose = null
);

/// <summary>Which message-form button the player clicked.</summary>
/// <param name="Button">The clicked button.</param>
public readonly record struct MessageFormResponse(MessageFormButton Button);

/// <summary>A message-form button.</summary>
/// <remarks>
/// The underlying values are the submit ordinals both carriers use: <c>0</c> is the upper
/// button and <c>1</c> the lower one.
/// </remarks>
public enum MessageFormButton
{
    /// <summary>The upper button.</summary>
    Button1 = 0,

    /// <summary>The lower button.</summary>
    Button2 = 1,
}
