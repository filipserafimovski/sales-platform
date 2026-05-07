using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;

public interface IReviewerSessionStore
{
    Task Create(ReviewerSession session, CancellationToken cancellationToken);

    Task HardDelete(string sessionId, CancellationToken cancellationToken);

    Task EnsureSchema(CancellationToken cancellationToken);

    Task<ReviewerSession?> GetActiveByBrowserSessionIdHash(
        string browserSessionIdHash,
        DateTime utcNow,
        CancellationToken cancellationToken
    );

    Task<ReviewerSession?> GetBySessionId(string sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReviewerSession>> GetExpiredSessions(
        DateTime utcNow,
        int limit,
        CancellationToken cancellationToken
    );

    Task UpdateState(
        string sessionId,
        string status,
        string stage,
        string? failureReason,
        CancellationToken cancellationToken
    );
}
