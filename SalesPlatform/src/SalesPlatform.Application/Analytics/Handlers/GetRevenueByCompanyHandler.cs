using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueByCompanyHandler(
    ILogger<GetRevenueByCompanyHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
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

        return await repository.Analytics.GetRevenueByCompany(
            query.StartDate,
            query.EndDate,
            cancellationToken
        );
    }
}
