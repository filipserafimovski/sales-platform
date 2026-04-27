using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Jobs;

public sealed class CleanupExpiredReviewerSessionsJob(
    ReviewerEnvironmentCleanupService reviewerEnvironmentCleanupService
) : IPlainBackgroundJob
{
    public Task ExecuteAsync()
    {
        return reviewerEnvironmentCleanupService.CleanupExpired(CancellationToken.None);
    }
}
