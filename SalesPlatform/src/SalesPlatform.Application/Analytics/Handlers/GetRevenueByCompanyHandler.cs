using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByCompanyHandler(
    ILogger<GetRevenueByCompanyHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    ICache cache
) : IQueryHandler<GetRevenueByCompanyQuery, IReadOnlyList<RevenueByCompany>>
{
    public async Task<IReadOnlyList<RevenueByCompany>> Handle(
        GetRevenueByCompanyQuery query,
        CancellationToken cancellationToken
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        logger.LogInformation(
            "Employee {EmployeeId} fetched revenue-by-company analytic",
            currentUser.EmployeeId
        );

        return await cache.GetOrSetAsync(
            CacheKeys.Analytics.RevenueByCompany(query.StartDate, query.EndDate),
            async () =>
                await repository.Analytics.GetRevenueByCompany(
                    query.StartDate,
                    query.EndDate,
                    cancellationToken
                ),
            TimeSpan.FromHours(1),
            cancellationToken
        );
    }
}
