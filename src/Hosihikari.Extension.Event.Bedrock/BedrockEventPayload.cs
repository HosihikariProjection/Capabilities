using System.Text.Json;
using ContractInteractAction = Hosihikari.Extension.Event.PlayerInteractAction;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>Parses the shim's string payloads into contract values.</summary>
internal static class BedrockEventPayload
{
    internal static readonly IReadOnlyDictionary<string, object> EmptyStates =
        new Dictionary<string, object>();

    /// <summary>Parses the shim's block-state JSON object (bool, string or int values).</summary>
    internal static bool TryParseBlockStates(
        string? json,
        out IReadOnlyDictionary<string, object> states
    )
    {
        states = EmptyStates;
        if (string.IsNullOrEmpty(json) || json == "{}")
        {
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var parsed = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                switch (property.Value.ValueKind)
                {
                    case JsonValueKind.True:
                        parsed[property.Name] = true;
                        break;
                    case JsonValueKind.False:
                        parsed[property.Name] = false;
                        break;
                    case JsonValueKind.String:
                        parsed[property.Name] = property.Value.GetString() ?? string.Empty;
                        break;
                    case JsonValueKind.Number when property.Value.TryGetInt32(out var number):
                        parsed[property.Name] = number;
                        break;
                    default:
                        return false;
                }
            }

            states = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Parses the shim's string array payloads (death message parameters, item lore).</summary>
    internal static bool TryParseStringArray(string? json, out IReadOnlyList<string> values)
    {
        values = Array.Empty<string>();
        if (string.IsNullOrEmpty(json) || json == "[]")
        {
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            var parsed = new List<string>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    return false;
                }

                parsed.Add(item.GetString() ?? string.Empty);
            }

            values = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Maps the native interaction action value onto the contract enum.</summary>
    internal static bool TryMapInteractAction(int value, out ContractInteractAction action)
    {
        switch (value)
        {
            case 0:
                action = ContractInteractAction.LeftClickBlock;
                return true;
            case 1:
                action = ContractInteractAction.RightClickBlock;
                return true;
            case 2:
                action = ContractInteractAction.LeftClickAir;
                return true;
            case 3:
                action = ContractInteractAction.RightClickAir;
                return true;
            default:
                action = default;
                return false;
        }
    }
}
