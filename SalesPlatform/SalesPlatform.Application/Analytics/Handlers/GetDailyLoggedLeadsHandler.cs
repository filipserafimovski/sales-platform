using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetDailyLoggedLeadsHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetDailyLoggedLeadsQuery, IReadOnlyList<DailyLoggedLeadsDto>>
{
    public async Task<IReadOnlyList<DailyLoggedLeadsDto>> Handle(GetDailyLoggedLeadsQuery query)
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

        return await repo.GetDailyLoggedLeads(query.StartDate, query.EndDate, query.SalesRepId);
    }
}
