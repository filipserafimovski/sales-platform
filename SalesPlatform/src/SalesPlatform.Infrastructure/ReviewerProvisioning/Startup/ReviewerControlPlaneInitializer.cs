using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Startup;

public sealed class ReviewerControlPlaneInitializer(
    ReviewerEnvironmentOptions options,
    IReviewerSessionStore store,
    ILogger<ReviewerControlPlaneInitializer> logger
) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation(
                "Reviewer provisioning is disabled because SALESPLATFORM_REVIEWER_ADMIN_CONNECTION is not configured."
            );
            return;
        }

        await store.EnsureSchema(cancellationToken);
        logger.LogInformation("Reviewer session control-plane schema is ready.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
