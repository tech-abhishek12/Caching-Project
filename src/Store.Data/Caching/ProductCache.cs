using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Store.Data.Caching;

/// <summary>Caches product data for a configured time, and clears all of it when a product changes.</summary>
public sealed class ProductCache(IMemoryCache cache, IOptions<CacheOptions> options, ILogger<ProductCache> logger)
{
    private readonly TimeSpan _expiration = TimeSpan.FromSeconds(options.Value.ExpirationSeconds);

    // Every entry is linked to the current source. Cancelling it expires all of them at once.
    private CancellationTokenSource _generation = new();

    // Read this before loading: if a write happens while the query runs, the token is already
    // cancelled by the time the result is stored, so the stale result expires immediately.
    private CancellationToken CurrentGeneration => Volatile.Read(ref _generation).Token;

    /// <summary>Returns the cached value, or loads and caches it. A null result is not cached.</summary>
    public async Task<T?> GetOrLoadAsync<T>(string key, Func<Task<T?>> load) where T : class
    {
        if (TryGet<T>(key, out var cached))
        {
            return cached;
        }

        var generation = CurrentGeneration;
        var value = await load();
        if (value is not null)
        {
            Store(key, value, generation);
        }

        return value;
    }

    /// <summary>Synchronous version, for loaders with no asynchronous API such as SqlDataAdapter.</summary>
    public T GetOrLoad<T>(string key, Func<T> load) where T : class
    {
        if (TryGet<T>(key, out var cached))
        {
            return cached;
        }

        var generation = CurrentGeneration;
        var value = load();
        Store(key, value, generation);
        return value;
    }

    /// <summary>
    /// Runs a write, then clears the cache. It clears on failure too, because a write can reach
    /// the database even when its response is lost.
    /// </summary>
    public async Task<T> ClearAfterAsync<T>(Func<Task<T>> write)
    {
        try
        {
            return await write();
        }
        finally
        {
            Interlocked.Exchange(ref _generation, new CancellationTokenSource()).Cancel();
            logger.LogInformation("Cache CLEARED");
        }
    }

    private bool TryGet<T>(string key, [NotNullWhen(true)] out T? value) where T : class
    {
        var found = cache.TryGetValue(key, out value) && value is not null;
        logger.LogInformation("Cache {Result} {Key}", found ? "HIT" : "MISS", key);
        return found;
    }

    private void Store<T>(string key, T value, CancellationToken generation) where T : class =>
        cache.Set(key, value, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = _expiration }
            .AddExpirationToken(new CancellationChangeToken(generation)));
}
