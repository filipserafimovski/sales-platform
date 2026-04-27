using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Jobs;

public sealed class ProvisionReviewerEnvironmentJob(
    ReviewerEnvironmentProvisioningService reviewerEnvironmentProvisioningService
) : IBackgroundJob
{
    public Task ExecuteAsync(string sessionId)
    {
        return reviewerEnvironmentProvisioningService.Provision(sessionId, CancellationToken.None);
    }
}
