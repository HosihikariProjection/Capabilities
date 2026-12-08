namespace Hosihikari.Extension.UI;

/// <summary>Which button the player clicked.</summary>
/// <param name="ButtonIndex">
/// The zero-based index into the form's buttons, not into its elements: adapters map the wire
/// element ordinal through the element list and drop submits that land on a non-button.
/// </param>
public readonly record struct ActionFormResponse(int ButtonIndex);
