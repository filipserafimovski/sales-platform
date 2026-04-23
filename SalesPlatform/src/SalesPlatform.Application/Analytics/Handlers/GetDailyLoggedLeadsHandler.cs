using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetDailyLoggedLeadsHandler(
    ILogger<GetDailyLoggedLeadsHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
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
                repository.Employees.IsManagedBy,
                cancellationToken
            );
        }
        else if (query.ManagerId is not null)
        {
            if (
                currentUser.Role is not EmployeeRole.Admin
                && (
                    currentUser.Role is not EmployeeRole.SalesManager
                    || currentUser.EmployeeId != query.ManagerId.Value
                )
            )
            {
                throw new ForbiddenException("Insufficient role.");
            }
        }
        else
        {
            AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        }

        logger.LogInformation(
            "Employee {EmployeeId} fetched daily logged leads analytic",
            currentUser.EmployeeId
        );

        return await repository.Analytics.GetDailyLoggedLeads(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesRepId,
            query.ManagerId
        );
    }
}
