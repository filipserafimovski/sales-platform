using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetDailyLoggedLeadsHandler(
    ILogger<GetDailyLoggedLeadsHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
) : IQueryHandler<GetDailyLoggedLeadsQuery, IReadOnlyList<DailyLoggedLeads>>
{
    public async Task<IReadOnlyList<DailyLoggedLeads>> Handle(
        GetDailyLoggedLeadsQuery query,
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
            "Employee {EmployeeId} fetched daily logged leads analytic",
            currentUser.EmployeeId
        );

        return await repo.GetDailyLoggedLeads(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesRepId
        );
    }
}
