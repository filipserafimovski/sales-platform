using SalesPlatform.Application.Common.Sorting;

namespace SalesPlatform.Infrastructure.Data.Repositories;

internal static class SqlSortBuilder
{
    public static string Build(
        string? sortBy,
        SortDirection sortDirection,
        IReadOnlyDictionary<string, string> allowedColumns,
        string defaultOrderBy,
        string secondaryOrderBy
    )
    {
        if (
            string.IsNullOrWhiteSpace(sortBy)
            || !allowedColumns.TryGetValue(sortBy.Trim(), out var column)
        )
        {
            return defaultOrderBy;
        }

        var direction = sortDirection == SortDirection.Asc ? "ASC" : "DESC";
        return $"{column} {direction}, {secondaryOrderBy}";
    }
}
