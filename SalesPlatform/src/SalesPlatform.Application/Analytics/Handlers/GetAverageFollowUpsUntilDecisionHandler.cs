using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetAverageFollowUpsUntilDecisionHandler(
    ILogger<GetAverageFollowUpsUntilDecisionHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetAverageFollowUpsUntilDecisionQuery, decimal?>
{
    public async Task<decimal?> Handle(
        GetAverageFollowUpsUntilDecisionQuery _,
        CancellationToken cancellationToken
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        logger.LogInformation(
            "Employee {EmployeeId} fetched average follow-ps until decision analytic",
            currentUser.EmployeeId
        );

        return await repository.Analytics.GetAverageFollowUpsUntilDecision(cancellationToken);
    }
}
