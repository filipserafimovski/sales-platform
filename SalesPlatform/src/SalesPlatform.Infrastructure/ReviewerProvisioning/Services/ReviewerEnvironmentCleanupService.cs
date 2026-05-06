using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;
using StackExchange.Redis;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

public sealed class ReviewerEnvironmentCleanupService(
    ReviewerEnvironmentOptions options,
    ReviewerDatabaseAdmin reviewerDatabaseAdmin,
    IReviewerSessionStore store,
    ConnectionMultiplexer multiplexer
)
{
    public async Task CleanupExpired(CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            return;
        }

        var sessions = await store.GetExpiredSessions(
            DateTime.UtcNow,
            options.CleanupBatchSize,
            cancellationToken
        );

        foreach (var session in sessions)
        {
            await CleanupSession(session, cancellationToken);
        }
    }

    private async Task CleanupSession(ReviewerSession session, CancellationToken cancellationToken)
    {
        await DeleteTenantRedisKeys(session.RedisNamespace, cancellationToken);
        await reviewerDatabaseAdmin.DropDatabase(session.DatabaseName, cancellationToken);
        await store.HardDelete(session.SessionId, cancellationToken);
    }

    private async Task DeleteTenantRedisKeys(
        string redisNamespace,
        CancellationToken cancellationToken
    )
    {
        var database = multiplexer.GetDatabase();
        var server = multiplexer.GetServer(multiplexer.GetEndPoints().First());
        var pattern = $"salesplatform:{redisNamespace}:*";
        var keys = new List<RedisKey>();

        await foreach (
            var key in server
                .KeysAsync(database.Database, pattern: pattern, pageSize: 1000)
                .WithCancellation(cancellationToken)
        )
        {
            keys.Add(key);
        }

        if (keys.Count > 0)
        {
            await database.KeyDeleteAsync(keys.ToArray());
        }
    }
}
