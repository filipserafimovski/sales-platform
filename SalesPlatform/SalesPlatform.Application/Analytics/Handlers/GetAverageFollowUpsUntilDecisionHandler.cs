using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetAverageFollowUpsUntilDecisionHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo
)
{
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IAnalyticsRepository _repo = repo;

    public async Task<decimal?> Handle(
        GetAverageFollowUpsUntilDecisionQuery query
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(_currentUser);

        return await _repo.GetAverageFollowUpsUntilDecision();
    }
}