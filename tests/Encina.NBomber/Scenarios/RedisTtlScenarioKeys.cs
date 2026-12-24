using Encina.NBomber.Scenarios.Caching;

namespace Encina.NBomber.Scenarios;

/// <summary>
/// Computes the Redis keys the TTL accuracy scenarios read back, mirroring the key rules of the
/// Redis cache and Redis distributed lock providers.
/// </summary>
internal static class RedisTtlScenarioKeys
{
    /// <summary>
    /// Returns the key a cache TTL scenario hands to the cache provider and the Redis key the provider stores.
    /// </summary>
    /// <param name="context">The cache scenario context.</param>
    /// <returns>The key to write through the provider and the key to read the TTL of.</returns>
    internal static (string WriteKey, string StoredKey) NextCacheTtlKeys(CacheScenarioContext context)
    {
        var key = context.NextCacheKeyWithPrefix("ttl");
        return (key, key);
    }

    /// <summary>
    /// Returns the Redis key the distributed lock provider stores for a resource.
    /// </summary>
    /// <param name="keyPrefix">The provider key prefix; may be empty.</param>
    /// <param name="resource">The locked resource.</param>
    /// <returns>The stored Redis key.</returns>
    internal static string LockStoredKey(string keyPrefix, string resource) => $"{keyPrefix}:{resource}";
}
