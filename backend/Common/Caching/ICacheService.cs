namespace SiteSync.API.Common.Caching;

/// <summary>
/// Centralized in-memory caching contract.
/// Abstracts IMemoryCache with strongly-typed retrieval, atomic factory execution,
/// and deterministic prefix-based cache invalidation.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Retrieves a cached item by key, or atomically invokes the async factory if not present,
    /// caches the result, and returns it.
    /// </summary>
    Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, TimeSpan? slidingExpiration = null);

    /// <summary>
    /// Attempts to retrieve a cached value by key.
    /// </summary>
    bool TryGetValue<T>(string key, out T? value);

    /// <summary>
    /// Explicitly stores a value in the cache with the specified expiration.
    /// </summary>
    void Set<T>(string key, T value, TimeSpan? expiration = null, TimeSpan? slidingExpiration = null);

    /// <summary>
    /// Removes a specific cached entry by key.
    /// </summary>
    void Remove(string key);

    /// <summary>
    /// Removes all cache entries whose keys start with the specified prefix.
    /// Used for domain-level or tenant-scoped bulk invalidations (e.g. "sub:org:10:", "plans:").
    /// </summary>
    void RemoveByPrefix(string prefix);

    /// <summary>
    /// Clears all tracked cache entries.
    /// </summary>
    void Clear();
}
