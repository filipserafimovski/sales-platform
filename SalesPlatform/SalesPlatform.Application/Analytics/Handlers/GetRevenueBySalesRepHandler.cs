using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueBySalesRepHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetRevenueBySalesRepQuery, IReadOnlyList<RevenueBySalesRepDto>>
{
    public async Task<IReadOnlyList<RevenueBySalesRepDto>> Handle(GetRevenueBySalesRepQuery query)
    {
        if (query.SalesRepId is not null)
        {
            await AnalyticsGuards.EnsureCanAccessSalesRepAnalytics(
                currentUser,
                query.SalesRepId.Value,
                employeeRepo.IsManagedBy
            );
        }
        else
        {
            AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        }

        return await repo.GetRevenueBySalesRep(
            query.StartDate,
            query.EndDate,
            query.SalesRepId
        );
    }
}