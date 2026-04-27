using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Infrastructure.Tenancy;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Locking;

public sealed class RedisDistributedLock(
    ConnectionMultiplexer mux,
    TenantRedisKeyFormatter tenantRedisKeyFormatter
) : IDistributedLock
{
    private readonly IDatabase _db = mux.GetDatabase();

    public async Task<IAsyncDisposable?> TryAcquireAsync(
        string key,
        TimeSpan expiry,
        CancellationToken cancellationToken
    )
    {
        var value = Guid.NewGuid().ToString();
        var fullKey = tenantRedisKeyFormatter.Format(key);

        var acquired = await _db.StringSetAsync(fullKey, value, expiry, When.NotExists);

        return !acquired ? null : new RedisLockHandle(_db, fullKey, value);
    }

    private sealed class RedisLockHandle(IDatabase db, string key, string value) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            const string script = """
                if redis.call('get', KEYS[1]) == ARGV[1]
                then
                    return redis.call('del', KEYS[1])
                else
                    return 0
                end
                """;

            await db.ScriptEvaluateAsync(script, [key], [value]);
        }
    }
}
