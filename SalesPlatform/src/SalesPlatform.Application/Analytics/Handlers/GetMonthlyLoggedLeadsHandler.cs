using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetMonthlyLoggedLeadsHandler(
    ILogger<GetMonthlyLoggedLeadsHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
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
                repository.Employees.IsManagedBy,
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

        return await repository.Analytics.GetMonthlyLoggedLeads(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesRepId
        );
    }
}
