using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;

namespace SiteSync.API.Common.Caching;

/// <summary>
/// Thread-safe in-memory cache service wrapping ASP.NET Core IMemoryCache.
/// Tracks active keys concurrently to provide deterministic prefix-based invalidation
/// without memory leaks via automatic post-eviction cleanup.
/// </summary>
public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<MemoryCacheService> _logger;
    private readonly ConcurrentDictionary<string, byte> _activeKeys = new(StringComparer.OrdinalIgnoreCase);

    public MemoryCacheService(IMemoryCache cache, ILogger<MemoryCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? expiration = null,
        TimeSpan? slidingExpiration = null)
    {
        if (_cache.TryGetValue(key, out T? cached) && cached is not null)
        {
            _logger.LogTrace("[Cache Hit] {Key}", key);
            return cached;
        }

        _logger.LogTrace("[Cache Miss] Loading {Key} from source", key);
        var freshValue = await factory();

        if (freshValue is not null)
        {
            Set(key, freshValue, expiration, slidingExpiration);
        }

        return freshValue;
    }

    public bool TryGetValue<T>(string key, out T? value)
    {
        if (_cache.TryGetValue(key, out T? cached) && cached is not null)
        {
            _logger.LogTrace("[Cache Hit] {Key}", key);
            value = cached;
            return true;
        }

        value = default;
        return false;
    }

    public void Set<T>(string key, T value, TimeSpan? expiration = null, TimeSpan? slidingExpiration = null)
    {
        if (value is null) return;

        var options = new MemoryCacheEntryOptions();

        if (expiration.HasValue)
        {
            options.SetAbsoluteExpiration(expiration.Value);
        }
        else
        {
            options.SetAbsoluteExpiration(TimeSpan.FromMinutes(15));
        }

        if (slidingExpiration.HasValue)
        {
            options.SetSlidingExpiration(slidingExpiration.Value);
        }

        // Automatic post-eviction callback ensures _activeKeys registry never leaks memory
        options.RegisterPostEvictionCallback((evictedKey, _, reason, _) =>
        {
            var k = evictedKey.ToString();
            if (k != null)
            {
                _activeKeys.TryRemove(k, out _);
                _logger.LogTrace("[Cache Evicted] {Key} (Reason: {Reason})", k, reason);
            }
        });

        _cache.Set(key, value, options);
        _activeKeys[key] = 0;
        _logger.LogTrace("[Cache Set] {Key} (Expires: {Exp}, Sliding: {Sliding})", key, expiration, slidingExpiration);
    }

    public void Remove(string key)
    {
        _cache.Remove(key);
        _activeKeys.TryRemove(key, out _);
        _logger.LogDebug("[Cache Invalidate] Removed key '{Key}'", key);
    }

    public void RemoveByPrefix(string prefix)
    {
        var keysToRemove = _activeKeys.Keys
            .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var key in keysToRemove)
        {
            _cache.Remove(key);
            _activeKeys.TryRemove(key, out _);
        }

        if (keysToRemove.Count > 0)
        {
            _logger.LogInformation("[Cache Invalidate] Purged {Count} keys matching prefix '{Prefix}'", keysToRemove.Count, prefix);
        }
    }

    public void Clear()
    {
        var allKeys = _activeKeys.Keys.ToList();
        foreach (var key in allKeys)
        {
            _cache.Remove(key);
            _activeKeys.TryRemove(key, out _);
        }
        _logger.LogInformation("[Cache Invalidate] Cleared all {Count} cache entries", allKeys.Count);
    }
}
