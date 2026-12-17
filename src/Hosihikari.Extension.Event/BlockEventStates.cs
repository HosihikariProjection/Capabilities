using System.Collections.ObjectModel;
using System.Text.Json;

namespace Hosihikari.Extension.Event;

/// <summary>Normalises the block-state map shared by the block event contracts.</summary>
internal static class BlockEventStates
{
    internal static readonly IReadOnlyDictionary<string, object> Empty =
        new ReadOnlyDictionary<string, object>(new Dictionary<string, object>());

    internal static IReadOnlyDictionary<string, object> Copy(
        IReadOnlyDictionary<string, object>? source
    )
    {
        if (source is null || source.Count == 0)
        {
            return Empty;
        }

        var sorted = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in source)
        {
            if (pair.Value is null)
            {
                throw new ArgumentException("Block state values cannot be null.", nameof(source));
            }

            sorted[pair.Key] = pair.Value;
        }

        return new ReadOnlyDictionary<string, object>(sorted);
    }

    internal static string? ToJson(IReadOnlyDictionary<string, object> states) =>
        states.Count == 0 ? null : JsonSerializer.Serialize(states);
}
