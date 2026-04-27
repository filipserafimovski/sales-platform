using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

public sealed class ReviewerSessionService(
    ReviewerEnvironmentOptions options,
    IReviewerSessionStore store,
    ITenantContextAccessor tenantContextAccessor
)
{
    public void ClearTenantContext()
    {
        tenantContextAccessor.Current = null;
    }

    public async Task<ReviewerProvisioningResult> CreateOrReuse(
        string browserSessionIdHash,
        CancellationToken cancellationToken
    )
    {
        var utcNow = DateTime.UtcNow;
        var existing = await store.GetActiveByBrowserSessionIdHash(
            browserSessionIdHash,
            utcNow,
            cancellationToken
        );

        if (existing is not null)
        {
            return new ReviewerProvisioningResult(existing, false);
        }

        var sessionId = Guid.NewGuid().ToString("N");
        var session = new ReviewerSession(
            sessionId,
            options.BuildDatabaseName(sessionId),
            ReviewerEnvironmentOptions.BuildRedisNamespace(sessionId),
            browserSessionIdHash,
            ReviewerSessionStatus.Provisioning,
            ReviewerProvisioningStage.Queued,
            utcNow,
            utcNow.Add(options.SessionTtl),
            BuildCredentials(sessionId),
            null
        );

        await store.Create(session, cancellationToken);
        return new ReviewerProvisioningResult(session, true);
    }

    public Task<ReviewerSession?> GetBySessionId(
        string sessionId,
        CancellationToken cancellationToken
    ) => store.GetBySessionId(sessionId, cancellationToken);

    public async Task<TenantContext?> ResolveTenantContext(
        string sessionId,
        CancellationToken cancellationToken
    )
    {
        var session = await store.GetBySessionId(sessionId, cancellationToken);
        if (session is null)
        {
            return null;
        }

        if (!string.Equals(session.Status, ReviewerSessionStatus.Ready, StringComparison.Ordinal))
        {
            return null;
        }

        if (session.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return null;
        }

        return new TenantContext(session.SessionId, session.DatabaseName, session.RedisNamespace);
    }

    public void SetTenantContext(TenantContext tenantContext)
    {
        tenantContextAccessor.Current = tenantContext;
    }

    private ReviewerCredentials BuildCredentials(string sessionId)
    {
        var suffix = sessionId[..8].ToLowerInvariant();

        return new ReviewerCredentials(
            $"admin.{suffix}@sales-platform.test",
            options.GeneratePassword(),
            $"manager.{suffix}@sales-platform.test",
            options.GeneratePassword(),
            $"salesrep.{suffix}@sales-platform.test",
            options.GeneratePassword()
        );
    }
}
