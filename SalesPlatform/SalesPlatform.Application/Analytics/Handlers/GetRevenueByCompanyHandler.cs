using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByCompanyHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<
    GetRevenueByCompanyQuery,
    IReadOnlyList<RevenueByCompany>
>
{
    public async Task<IReadOnlyList<RevenueByCompany>> Handle(GetRevenueByCompanyQuery query)
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        
        return await repo.GetRevenueByCompany(query.StartDate, query.EndDate);
    }
}