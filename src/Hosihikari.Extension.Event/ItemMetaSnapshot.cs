using System.Collections.ObjectModel;

namespace Hosihikari.Extension.Event;

/// <summary>An immutable snapshot of the metadata attached to an item stack.</summary>
/// <remarks>
/// <see cref="Data"/> is the carrier's legacy data/aux value. <see cref="DisplayName"/> is the
/// custom display name when one is set, and empty otherwise. <see cref="Lore"/> holds the custom
/// lore lines in carrier order, and is empty when none is set. Carriers fill the fields they can
/// read: Endstone fills the data value and the item meta display name/lore, LeviLamina fills
/// them from the projected item stack on pickup, and the self-hosted Bedrock v6 bridge fills the
/// data value plus custom name/lore when it reports them. Fields a carrier cannot expose stay at
/// their defaults.
/// </remarks>
public sealed class ItemMetaSnapshot
{
    /// <summary>The empty snapshot used when a carrier reported no metadata.</summary>
    public static ItemMetaSnapshot Empty { get; } = new();

    /// <summary>Creates a snapshot of item metadata.</summary>
    /// <param name="data">The carrier's legacy data/aux value.</param>
    /// <param name="displayName">The custom display name, or <see langword="null"/> when unset.</param>
    /// <param name="lore">The custom lore lines, or <see langword="null"/> when none are set.</param>
    public ItemMetaSnapshot(
        int data = 0,
        string? displayName = null,
        IReadOnlyList<string>? lore = null
    )
    {
        Data = data;
        DisplayName = displayName ?? string.Empty;
        Lore =
            lore is { Count: > 0 }
                ? new ReadOnlyCollection<string>(new List<string>(lore))
                : Array.Empty<string>();
    }

    /// <summary>The carrier's legacy data/aux value, or <c>0</c> when unset.</summary>
    public int Data { get; }

    /// <summary>The custom display name, or empty when the stack has none.</summary>
    public string DisplayName { get; }

    /// <summary>The custom lore lines in carrier order; empty when none are set.</summary>
    public IReadOnlyList<string> Lore { get; }
}
