using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetMonthlyLoggedLeadsHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetMonthlyLoggedLeadsQuery, IReadOnlyList<MonthlyLoggedLeadsDto>>
{
    public async Task<IReadOnlyList<MonthlyLoggedLeadsDto>> Handle(GetMonthlyLoggedLeadsQuery query)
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

        return await repo.GetMonthlyLoggedLeads(query.StartDate, query.EndDate, query.SalesRepId);
    }
}
