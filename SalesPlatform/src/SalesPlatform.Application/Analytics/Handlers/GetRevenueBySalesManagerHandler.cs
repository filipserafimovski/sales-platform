using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueBySalesManagerHandler(
    ILogger<GetRevenueBySalesManagerHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetRevenueBySalesManagerQuery, IReadOnlyList<RevenueBySalesManager>>
{
    public async Task<IReadOnlyList<RevenueBySalesManager>> Handle(
        GetRevenueBySalesManagerQuery query,
        CancellationToken cancellationToken
    )
    {
        if (query.SalesManagerId is not null)
        {
            AnalyticsGuards.EnsureCanAccessManagerAnalytics(
                currentUser,
                query.SalesManagerId.Value
            );
        }
        else
        {
            AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        }

        logger.LogInformation(
            "Employee {EmployeeId} fetched revenue-by-sales-manager analytic",
            currentUser.EmployeeId
        );

        return await repository.Analytics.GetRevenueBySalesManager(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesManagerId
        );
    }
}
