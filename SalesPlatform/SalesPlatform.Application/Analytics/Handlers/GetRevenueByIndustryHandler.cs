using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByIndustryHandler(ICurrentUser currentUser, IAnalyticsRepository repo)
    : IQueryHandler<GetRevenueByIndustryQuery, IReadOnlyList<RevenueByIndustry>>
{
    public async Task<IReadOnlyList<RevenueByIndustry>> Handle(
        GetRevenueByIndustryQuery query
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        
        return await repo.GetRevenueByIndustry(query.StartDate, query.EndDate);
    }
}