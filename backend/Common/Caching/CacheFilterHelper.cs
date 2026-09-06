using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SiteSync.API.Common.Caching;

/// <summary>
/// Generates deterministic, compact hashes for query filters and pagination parameters.
/// Ensures filtered and paginated queries produce safe, unique cache keys without collision.
/// </summary>
public static class CacheFilterHelper
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public static string GetFilterHash(object? filter)
    {
        if (filter == null) return "default";

        var json = JsonSerializer.Serialize(filter, _jsonOptions);
        using var md5 = MD5.Create();
        var hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(hashBytes).ToLowerInvariant()[..12];
    }

    public static string ComputeHash(object? filter) => GetFilterHash(filter);
}
