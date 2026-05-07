using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure.Tests.ReviewerProvisioning;

public class ReviewerSessionServiceTests
{
    [Test]
    public async Task CreateOrReuse_ReusesActiveSession_WhenStoreReturnsOne()
    {
        var existing = CreateSession(
            sessionId: "existing",
            status: ReviewerSessionStatus.Ready,
            expiresAtUtc: DateTime.UtcNow.AddMinutes(20)
        );
        var store = new FakeReviewerSessionStore { ActiveSession = existing };
        var service = CreateService(store);

        var result = await service.CreateOrReuse("fingerprint", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Session, Is.EqualTo(existing));
            Assert.That(result.Created, Is.False);
        });
        Assert.That(store.CreatedSessions, Is.Empty);
    }

    [Test]
    public async Task CreateOrReuse_CreatesProvisioningSession_WhenNoActiveSessionExists()
    {
        var store = new FakeReviewerSessionStore();
        var service = CreateService(store);

        var result = await service.CreateOrReuse("fingerprint", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Created, Is.True);
            Assert.That(result.Session.Status, Is.EqualTo(ReviewerSessionStatus.Provisioning));
            Assert.That(result.Session.Stage, Is.EqualTo(ReviewerProvisioningStage.Queued));
            Assert.That(result.Session.DatabaseName, Does.StartWith("sales_platform_tenant_"));
            Assert.That(result.Session.RedisNamespace, Does.StartWith("tenant:"));
            Assert.That(result.Session.Credentials.AdminPassword, Is.Not.Empty);
            Assert.That(store.CreatedSessions, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task ResolveTenantContext_ReturnsNull_WhenSessionIsNotReady()
    {
        var store = new FakeReviewerSessionStore
        {
            SessionById = CreateSession(
                sessionId: "pending",
                status: ReviewerSessionStatus.Provisioning,
                expiresAtUtc: DateTime.UtcNow.AddMinutes(20)
            ),
        };
        var service = CreateService(store);

        var tenantContext = await service.ResolveTenantContext("pending", CancellationToken.None);

        Assert.That(tenantContext, Is.Null);
    }

    [Test]
    public async Task ResolveTenantContext_ReturnsTenantContext_WhenSessionIsReady()
    {
        var store = new FakeReviewerSessionStore
        {
            SessionById = CreateSession(
                sessionId: "ready-session",
                status: ReviewerSessionStatus.Ready,
                expiresAtUtc: DateTime.UtcNow.AddMinutes(20)
            ),
        };
        var service = CreateService(store);

        var tenantContext = await service.ResolveTenantContext(
            "ready-session",
            CancellationToken.None
        );

        Assert.Multiple(() =>
        {
            Assert.That(tenantContext, Is.Not.Null);
            Assert.That(tenantContext!.SessionId, Is.EqualTo("ready-session"));
            Assert.That(tenantContext.DatabaseName, Is.EqualTo("tenant_db"));
            Assert.That(tenantContext.RedisNamespace, Is.EqualTo("tenant:ready-session"));
        });
    }

    [Test]
    public void SetTenantContext_AndClearTenantContext_UpdateAccessor()
    {
        var accessor = new TenantContextAccessor();
        var service = CreateService(new FakeReviewerSessionStore(), accessor);
        var tenantContext = new TenantContext("session-1", "tenant_db", "tenant:session-1");

        service.SetTenantContext(tenantContext);

        Assert.That(accessor.Current, Is.EqualTo(tenantContext));

        service.ClearTenantContext();

        Assert.That(accessor.Current, Is.Null);
    }

    private static ReviewerSessionService CreateService(
        FakeReviewerSessionStore store,
        TenantContextAccessor? accessor = null
    )
    {
        return new ReviewerSessionService(
            new ReviewerEnvironmentOptions
            {
                DatabaseNamePrefix = "sales_platform_tenant",
                PasswordBytes = 16,
                SessionTtl = TimeSpan.FromHours(1),
                ToolsRootPath = "/tmp/tools",
            },
            store,
            accessor ?? new TenantContextAccessor()
        );
    }

    private static ReviewerSession CreateSession(
        string sessionId,
        string status,
        DateTime expiresAtUtc
    )
    {
        return new ReviewerSession(
            sessionId,
            "tenant_db",
            $"tenant:{sessionId}",
            "fingerprint",
            status,
            ReviewerProvisioningStage.Ready,
            DateTime.UtcNow.AddMinutes(-5),
            expiresAtUtc,
            new ReviewerCredentials(
                "admin@test.local",
                "password-1",
                "manager@test.local",
                "password-2",
                "salesrep@test.local",
                "password-3"
            ),
            null
        );
    }

    private sealed class FakeReviewerSessionStore : IReviewerSessionStore
    {
        public ReviewerSession? ActiveSession { get; init; }
        public List<ReviewerSession> CreatedSessions { get; } = [];
        public ReviewerSession? SessionById { get; init; }

        public Task Create(ReviewerSession session, CancellationToken cancellationToken)
        {
            CreatedSessions.Add(session);
            return Task.CompletedTask;
        }

        public Task HardDelete(string sessionId, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task EnsureSchema(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<ReviewerSession?> GetActiveByBrowserSessionIdHash(
            string browserSessionIdHash,
            DateTime utcNow,
            CancellationToken cancellationToken
        ) => Task.FromResult(ActiveSession);

        public Task<ReviewerSession?> GetBySessionId(
            string sessionId,
            CancellationToken cancellationToken
        ) => Task.FromResult(SessionById);

        public Task<IReadOnlyList<ReviewerSession>> GetExpiredSessions(
            DateTime utcNow,
            int limit,
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyList<ReviewerSession>>([]);

        public Task UpdateState(
            string sessionId,
            string status,
            string stage,
            string? failureReason,
            CancellationToken cancellationToken
        ) => Task.CompletedTask;
    }
}
