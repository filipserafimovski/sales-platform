using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetMonthlyLoggedLeadsHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetMonthlyLoggedLeadsQuery, IReadOnlyList<MonthlyLoggedLeads>>
{
    public async Task<IReadOnlyList<MonthlyLoggedLeads>> Handle(GetMonthlyLoggedLeadsQuery query)
    {
        if (query.SalesRepId is not null)
        {
            await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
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
