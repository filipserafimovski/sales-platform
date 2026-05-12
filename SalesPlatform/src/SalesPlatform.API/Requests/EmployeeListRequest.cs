using SalesPlatform.Domain.Enums;
using Directions = SalesPlatform.Application.Common.Sorting.SortDirection;

namespace SalesPlatform.API.Requests;

public sealed class EmployeeListRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    public int Page { get; init; } = DefaultPage;
    public int PageSize { get; init; } = DefaultPageSize;
    public long? ManagerId { get; init; }
    public EmployeeRole? Role { get; init; }
    public string? Search { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }

    public int GetNormalizedPage() => Math.Max(Page, DefaultPage);

    public int GetNormalizedPageSize() => Math.Clamp(PageSize, 1, MaxPageSize);

    public string? GetNormalizedSearch() =>
        string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    public string? GetNormalizedSortBy() =>
        string.IsNullOrWhiteSpace(SortBy) ? null : SortBy.Trim();

    public Directions GetNormalizedSortDirection() =>
        string.Equals(SortDirection, "asc", StringComparison.OrdinalIgnoreCase)
            ? Directions.Asc
            : Directions.Desc;
}
