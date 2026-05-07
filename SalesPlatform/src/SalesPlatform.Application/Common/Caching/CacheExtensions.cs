using System.Collections.Concurrent;
using SalesPlatform.Application.Abstractions.Caching;

namespace SalesPlatform.Application.Common.Caching;

public static class CacheExtensions
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();

    public static async Task<T> GetOrSetAsync<T>(
        this ICache cache,
        string key,
        Func<Task<T?>> fetchFromDb,
        TimeSpan ttl,
        CancellationToken cancellationToken = default
    )
    {
        var myLock = Locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

        var lockAcquired = await myLock.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        if (!lockAcquired)
        {
            throw new TimeoutException($"Timed out waiting for cache lock '{key}'.");
        }

        try
        {
            var cached = await cache.GetAsync<T>(key, cancellationToken);
            if (cached is not null)
            {
                return cached;
            }

            var result = await fetchFromDb();
            if (result is null)
            {
                throw new InvalidOperationException("Cache factory returned null");
            }

            var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 500));
            await cache.SetAsync(key, result, ttl + jitter, cancellationToken);

            return result;
        }
        finally
        {
            myLock.Release();

            if (myLock.CurrentCount == 1)
            {
                Locks.TryRemove(key, out _);
                myLock.Dispose();
            }
        }
    }
}
