using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SiteSync.API.Common.JsonConverters;

/// <summary>
/// Ensures all DateTime values are serialized with explicit ISO 8601 UTC timezone designation ('Z')
/// and strict colon separators (HH:mm:ss.fffZ) using CultureInfo.InvariantCulture.
/// Prevents local culture/OS regional settings from replacing colons with dots or other separators.
/// </summary>
public class UtcDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && reader.TryGetDateTime(out var dt))
        {
            return dt.Kind switch
            {
                DateTimeKind.Unspecified => DateTime.SpecifyKind(dt, DateTimeKind.Utc),
                DateTimeKind.Local => dt.ToUniversalTime(),
                _ => dt
            };
        }

        return reader.GetDateTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => value
        };

        writer.WriteStringValue(utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
    }
}

public class NullableUtcDateTimeConverter : JsonConverter<DateTime?>
{
    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;

        if (reader.TokenType == JsonTokenType.String && reader.TryGetDateTime(out var dt))
        {
            return dt.Kind switch
            {
                DateTimeKind.Unspecified => DateTime.SpecifyKind(dt, DateTimeKind.Utc),
                DateTimeKind.Local => dt.ToUniversalTime(),
                _ => dt
            };
        }

        return reader.GetDateTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (!value.HasValue)
        {
            writer.WriteNullValue();
            return;
        }

        var val = value.Value;
        var utc = val.Kind switch
        {
            DateTimeKind.Unspecified => DateTime.SpecifyKind(val, DateTimeKind.Utc),
            DateTimeKind.Local => val.ToUniversalTime(),
            _ => val
        };

        writer.WriteStringValue(utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
    }
}
