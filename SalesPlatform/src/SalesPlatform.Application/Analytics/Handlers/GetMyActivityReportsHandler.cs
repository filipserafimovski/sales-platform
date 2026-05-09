using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetMyActivityReportsHandler(
    ILogger<GetMyActivityReportsHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetMyActivityReportsQuery, PagedResult<ActivityReportRecord>>
{
    public async Task<PagedResult<ActivityReportRecord>> Handle(
        GetMyActivityReportsQuery query,
        CancellationToken cancellationToken
    )
    {
        var reports = await repository.Analytics.GetActivityReportsRequestedBy(
            currentUser.EmployeeId,
            query.Page,
            query.PageSize,
            cancellationToken,
            sortBy: query.SortBy,
            sortDirection: query.SortDirection
        );

        logger.LogInformation(
            "Employee {EmployeeId} fetched activity report history page {Page} with page size {PageSize}",
            currentUser.EmployeeId,
            query.Page,
            query.PageSize
        );

        return reports;
    }
}
