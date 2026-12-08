namespace Hosihikari.Extension.UI;

/// <summary>A form that was shown to a player.</summary>
/// <remarks>
/// A handle stays live while the form can still be updated. The response callback sees it
/// already dead, so a handler can test <see cref="IsLive"/> instead of tracking state itself.
/// Disposing only stops updates; the player's answer still arrives.
/// </remarks>
public interface IFormHandle : IDisposable
{
    /// <summary>Whether the form is still open and can be updated.</summary>
    bool IsLive { get; }

    /// <summary>Whether the carrier can update a shown form at all.</summary>
    bool SupportsUpdate { get; }

    /// <summary>
    /// Re-sends the form with new text. Omitted parts keep their current value.
    /// </summary>
    /// <param name="content">The new body text, or <see langword="null"/> to keep it.</param>
    /// <param name="title">The new title, or <see langword="null"/> to keep it.</param>
    /// <returns>
    /// Whether the update was issued. Carriers without updates return <see langword="false"/>,
    /// and a live form can still return <see langword="false"/> when the send fails.
    /// </returns>
    bool TryUpdate(string? content = null, string? title = null);
}
