using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;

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
