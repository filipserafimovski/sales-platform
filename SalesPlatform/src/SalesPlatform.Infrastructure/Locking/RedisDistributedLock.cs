using SalesPlatform.Application.Abstractions.Locking;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Locking;

public sealed class RedisDistributedLock(ConnectionMultiplexer mux) : IDistributedLock
{
    private readonly IDatabase _db = mux.GetDatabase();

    public async Task<IAsyncDisposable?> TryAcquireAsync(
        string key,
        TimeSpan expiry,
        CancellationToken cancellationToken
    )
    {
        var value = Guid.NewGuid().ToString();

        var acquired = await _db.StringSetAsync(key, value, expiry, When.NotExists);

        return !acquired ? null : new RedisLockHandle(_db, key, value);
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
