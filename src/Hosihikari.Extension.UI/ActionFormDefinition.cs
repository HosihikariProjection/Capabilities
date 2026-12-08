namespace Hosihikari.Extension.UI;

/// <summary>A form with a list of elements; buttons among them are the only clickable ones.</summary>
/// <param name="Title">The form title.</param>
/// <param name="Content">The body text.</param>
/// <param name="Elements">The elements, in display order.</param>
public sealed record ActionFormDefinition(
    string Title,
    string Content,
    IReadOnlyList<ActionFormElementDefinition> Elements
)
{
    /// <summary>A form made of buttons only.</summary>
    /// <param name="title">The form title.</param>
    /// <param name="content">The body text.</param>
    /// <param name="buttons">The buttons, in display order.</param>
    public ActionFormDefinition(
        string title,
        string content,
        IReadOnlyList<ActionButtonDefinition> buttons
    )
        : this(title, content, (IReadOnlyList<ActionFormElementDefinition>)buttons) { }
}
