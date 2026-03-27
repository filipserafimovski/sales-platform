using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueBySalesRepHandler(
    ILogger<GetRevenueBySalesRepHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetRevenueBySalesRepQuery, IReadOnlyList<RevenueBySalesRep>>
{
    public async Task<IReadOnlyList<RevenueBySalesRep>> Handle(
        GetRevenueBySalesRepQuery query,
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
            "Employee {EmployeeId} fetched revenue-by-sales-rep analytic",
            currentUser.EmployeeId
        );

        return await repository.Analytics.GetRevenueBySalesRep(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesRepId
        );
    }
}
