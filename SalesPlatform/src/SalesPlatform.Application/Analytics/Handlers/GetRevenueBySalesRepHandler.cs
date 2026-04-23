using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueBySalesRepHandler(
    ILogger<GetRevenueBySalesRepHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    ICache cache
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
        else if (query.ManagerId is not null)
        {
            AnalyticsGuards.EnsureCanAccessManagerScopedAnalytics(
                currentUser,
                query.ManagerId.Value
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

        return await cache.GetOrSetAsync(
            CacheKeys.Analytics.RevenueBySalesRep(
                query.SalesRepId,
                query.ManagerId,
                query.StartDate,
                query.EndDate
            ),
            async () =>
                await repository.Analytics.GetRevenueBySalesRep(
                    query.StartDate,
                    query.EndDate,
                    cancellationToken,
                    query.SalesRepId,
                    query.ManagerId
                ),
            TimeSpan.FromHours(1),
            cancellationToken
        );
    }
}
