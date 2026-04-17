using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetMyActivityReportsHandler(
    ILogger<GetMyActivityReportsHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetMyActivityReportsQuery, IReadOnlyList<ActivityReportRecord>>
{
    public async Task<IReadOnlyList<ActivityReportRecord>> Handle(
        GetMyActivityReportsQuery query,
        CancellationToken cancellationToken
    )
    {
        var reports = await repository.Analytics.GetActivityReportsRequestedBy(
            currentUser.EmployeeId,
            cancellationToken
        );

        logger.LogInformation(
            "Employee {EmployeeId} fetched their activity report history",
            currentUser.EmployeeId
        );

        return reports;
    }
}
