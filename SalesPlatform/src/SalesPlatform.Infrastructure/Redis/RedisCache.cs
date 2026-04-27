using System.Text.Json;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Infrastructure.Tenancy;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.Redis;

public sealed class RedisCache(
    ConnectionMultiplexer mux,
    TenantRedisKeyFormatter tenantRedisKeyFormatter,
    ILogger<RedisCache> logger
) : ICache
{
    private readonly IDatabase _db = mux.GetDatabase();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var fullKey = tenantRedisKeyFormatter.Format(key);

        var value = await _db.StringGetAsync(fullKey);

        if (value.IsNullOrEmpty)
        {
            logger.LogInformation("CACHE MISS: {Key}", fullKey);
            return default;
        }

        logger.LogInformation("CACHE HIT: {Key}", fullKey);

        try
        {
            return JsonSerializer.Deserialize<T>(value.ToString(), JsonOptions);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Redis deserialization failed for key {Key}", fullKey);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default
    )
    {
        var fullKey = tenantRedisKeyFormatter.Format(key);

        var json = JsonSerializer.Serialize(value, JsonOptions);

        await _db.StringSetAsync(fullKey, json, expiry, When.Always, CommandFlags.None);

        logger.LogInformation("CACHE SET: {Key} (Expiry: {Expiry})", fullKey, expiry);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullKey = tenantRedisKeyFormatter.Format(key);
        await _db.KeyDeleteAsync(fullKey);
    }

    public async Task RemoveByPrefixAsync(string keyPrefix, CancellationToken cancellationToken)
    {
        var fullPrefix = tenantRedisKeyFormatter.Format(keyPrefix);

        var endpoints = _db.Multiplexer.GetEndPoints();
        var server = _db.Multiplexer.GetServer(endpoints.First());

        var keys = new List<RedisKey>();

        await foreach (
            var key in server
                .KeysAsync(database: _db.Database, pattern: fullPrefix + "*", pageSize: 1000)
                .WithCancellation(cancellationToken)
        )
        {
            keys.Add(key);
        }

        if (keys.Count == 0)
        {
            return;
        }

        await _db.KeyDeleteAsync(keys.ToArray());

        logger.LogInformation(
            "CACHE PREFIX INVALIDATION: {Prefix} removed {Count} keys",
            fullPrefix,
            keys.Count
        );
    }
}
