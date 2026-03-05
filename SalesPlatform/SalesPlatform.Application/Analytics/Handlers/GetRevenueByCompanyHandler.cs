using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByCompanyHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<
    GetRevenueByCompanyQuery,
    IReadOnlyList<RevenueByCompanyDto>
>
{
    public async Task<IReadOnlyList<RevenueByCompanyDto>> Handle(GetRevenueByCompanyQuery query)
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        
        return await repo.GetRevenueByCompany(query.StartDate, query.EndDate);
    }
}