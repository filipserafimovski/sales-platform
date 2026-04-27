namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;

public interface ITurnstileVerifier
{
    Task Verify(string token, string? remoteIp, CancellationToken cancellationToken);
}
