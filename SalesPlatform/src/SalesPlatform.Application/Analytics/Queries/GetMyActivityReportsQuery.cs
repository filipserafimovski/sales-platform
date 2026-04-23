using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GetMyActivityReportsQuery(int Page, int PageSize)
    : IQuery<PagedResult<ActivityReportRecord>>;
