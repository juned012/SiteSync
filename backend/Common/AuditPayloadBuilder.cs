using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SiteSync.API.Common;

public static class AuditPayloadBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Build(
        string summary,
        object? payload = null,
        Dictionary<string, object>? diffs = null,
        object? previousState = null)
    {
        var data = new Dictionary<string, object?>
        {
            ["summary"] = summary,
            ["timestamp"] = DateTime.UtcNow
        };

        if (diffs != null && diffs.Count > 0)
        {
            data["diffs"] = diffs;
        }

        if (payload != null)
        {
            data["payload"] = payload;
        }

        if (previousState != null)
        {
            data["previousState"] = previousState;
        }

        return JsonSerializer.Serialize(data, JsonOptions);
    }

    /// <summary>
    /// Utility helper to record a field difference only if the value has changed.
    /// </summary>
    public static void AddDiffIfChanged<T>(Dictionary<string, object> diffs, string fieldName, T oldValue, T newValue)
    {
        if (!EqualityComparer<T>.Default.Equals(oldValue, newValue))
        {
            diffs[fieldName] = new { Old = oldValue, New = newValue };
        }
    }
}
