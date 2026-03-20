using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueBySalesRepHandler(
    ILogger<GetRevenueBySalesRepHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository repo,
    IEmployeeRepository employeeRepo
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
                employeeRepo.IsManagedBy,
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

        return await repo.GetRevenueBySalesRep(
            query.StartDate,
            query.EndDate,
            cancellationToken,
            query.SalesRepId
        );
    }
}
