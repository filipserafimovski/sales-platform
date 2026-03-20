using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetHighestGrossingProductsHandler(
    ILogger<GetHighestGrossingProductsHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<GetHighestGrossingProductsQuery, IReadOnlyList<HighestGrossingProduct>>
{
    public async Task<IReadOnlyList<HighestGrossingProduct>> Handle(
        GetHighestGrossingProductsQuery query,
        CancellationToken cancellationToken
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        logger.LogInformation(
            "Employee {EmployeeId} fetched top {Limit} highest grossing products analytic",
            currentUser.EmployeeId,
            query.Limit
        );

        return await repo.GetHighestGrossingProducts(
            query.Limit,
            query.StartDate,
            query.EndDate,
            cancellationToken
        );
    }
}
