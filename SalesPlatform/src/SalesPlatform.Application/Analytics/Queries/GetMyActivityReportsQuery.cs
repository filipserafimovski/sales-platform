using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GetMyActivityReportsQuery(
    int Page,
    int PageSize,
    string? SortBy = null,
    SortDirection SortDirection = SortDirection.Desc
) : IQuery<PagedResult<ActivityReportRecord>>;
