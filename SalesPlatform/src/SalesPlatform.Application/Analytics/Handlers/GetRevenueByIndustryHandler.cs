using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByIndustryHandler(
    ILogger<GetRevenueByIndustryHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    ICache cache
) : IQueryHandler<GetRevenueByIndustryQuery, IReadOnlyList<RevenueByIndustry>>
{
    public async Task<IReadOnlyList<RevenueByIndustry>> Handle(
        GetRevenueByIndustryQuery query,
        CancellationToken cancellationToken
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        logger.LogInformation(
            "Employee {EmployeeId} fetched revenue-by-industry analytic",
            currentUser.EmployeeId
        );

        return await cache.GetOrSetAsync(
            CacheKeys.Analytics.RevenueByIndustry(query.StartDate, query.EndDate),
            async () =>
                await repository.Analytics.GetRevenueByIndustry(
                    query.StartDate,
                    query.EndDate,
                    cancellationToken
                ),
            TimeSpan.FromHours(1),
            cancellationToken
        );
    }
}
