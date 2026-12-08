namespace Hosihikari.Extension.UI;

/// <summary>One entry in an action form's element list.</summary>
/// <remarks>
/// Elements occupy wire slots in the order they are added. Only <see cref="ActionButtonDefinition"/>
/// takes a click; the others are decoration, and a submit that lands on one is ignored.
/// </remarks>
public abstract record ActionFormElementDefinition;

/// <summary>A title bar element.</summary>
/// <param name="Text">The text the player sees.</param>
public sealed record ActionFormHeaderDefinition(string Text) : ActionFormElementDefinition;

/// <summary>A plain text element.</summary>
/// <param name="Text">The text the player sees.</param>
public sealed record ActionFormLabelDefinition(string Text) : ActionFormElementDefinition;

/// <summary>A horizontal rule element.</summary>
public sealed record ActionFormDividerDefinition : ActionFormElementDefinition;
