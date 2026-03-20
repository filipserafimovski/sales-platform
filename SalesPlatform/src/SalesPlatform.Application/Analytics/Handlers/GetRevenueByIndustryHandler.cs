using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByIndustryHandler(
    ILogger<GetRevenueByIndustryHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository repo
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

        return await repo.GetRevenueByIndustry(query.StartDate, query.EndDate, cancellationToken);
    }
}
