namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

public sealed record ReviewerSession(
    string SessionId,
    string DatabaseName,
    string RedisNamespace,
    string BrowserSessionIdHash,
    string Status,
    string Stage,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    ReviewerCredentials Credentials,
    string? FailureReason
);
