using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetAverageFollowUpsUntilDecisionHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<GetAverageFollowUpsUntilDecisionQuery, decimal?>
{
    public async Task<decimal?> Handle(
        GetAverageFollowUpsUntilDecisionQuery _
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        return await repo.GetAverageFollowUpsUntilDecision();
    }
}