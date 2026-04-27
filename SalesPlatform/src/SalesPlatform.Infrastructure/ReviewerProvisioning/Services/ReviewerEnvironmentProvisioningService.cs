using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Models;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Services;

public sealed class ReviewerEnvironmentProvisioningService(
    ReviewerEnvironmentOptions options,
    ReviewerDatabaseAdmin reviewerDatabaseAdmin,
    ReviewerToolRunner reviewerToolRunner,
    IReviewerSessionStore store
)
{
    public async Task Provision(string sessionId, CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            throw new InvalidOperationException("Reviewer provisioning is not configured.");
        }

        var session =
            await store.GetBySessionId(sessionId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Reviewer session '{sessionId}' was not found."
            );

        try
        {
            await store.UpdateState(
                sessionId,
                ReviewerSessionStatus.Provisioning,
                ReviewerProvisioningStage.ProvisioningDatabase,
                null,
                cancellationToken
            );

            await reviewerDatabaseAdmin.CreateDatabase(session.DatabaseName, cancellationToken);

            var connectionString = reviewerToolRunner.BuildTenantConnectionString(
                session.DatabaseName
            );

            await reviewerToolRunner.RunMigrator(connectionString, cancellationToken);

            await store.UpdateState(
                sessionId,
                ReviewerSessionStatus.Provisioning,
                ReviewerProvisioningStage.Seeding,
                null,
                cancellationToken
            );

            await reviewerToolRunner.RunSeeder(
                connectionString,
                session.Credentials,
                cancellationToken
            );

            await store.UpdateState(
                sessionId,
                ReviewerSessionStatus.Ready,
                ReviewerProvisioningStage.Ready,
                null,
                cancellationToken
            );
        }
        catch (Exception ex)
        {
            await store.UpdateState(
                sessionId,
                ReviewerSessionStatus.Failed,
                ReviewerProvisioningStage.Failed,
                ex.Message,
                cancellationToken
            );

            throw;
        }
    }
}
