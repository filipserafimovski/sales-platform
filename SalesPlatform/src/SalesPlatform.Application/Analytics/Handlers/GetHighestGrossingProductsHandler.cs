using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetHighestGrossingProductsHandler(
    ILogger<GetHighestGrossingProductsHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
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

        return await repository.Analytics.GetHighestGrossingProducts(
            query.Limit,
            query.StartDate,
            query.EndDate,
            cancellationToken
        );
    }
}
