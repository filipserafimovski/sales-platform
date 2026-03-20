using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetMonthlyLoggedLeadsHandler(
    ILogger<GetMonthlyLoggedLeadsHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetMonthlyLoggedLeadsQuery, IReadOnlyList<MonthlyLoggedLeads>>
{
    public async Task<IReadOnlyList<MonthlyLoggedLeads>> Handle(
        GetMonthlyLoggedLeadsQuery query,
        CancellationToken cancellationToken
    )
    {
        if (query.SalesRepId is not null)
        {
            await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
                currentUser,
                query.SalesRepId.Value,
                employeeRepo.IsManagedBy,
                cancellationToken
            );
        }
        else
        {
            AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        }

        logger.LogInformation(
            "Employee {EmployeeId} fetched monthly logged leads analytic",
            currentUser.EmployeeId
        );

        return await repo.GetMonthlyLoggedLeads(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesRepId
        );
    }
}
