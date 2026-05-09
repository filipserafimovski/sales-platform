namespace SalesPlatform.Application.Common.Sorting;

public sealed record SortOptions(string? SortBy, SortDirection SortDirection)
{
    public static readonly SortOptions Default = new(null, SortDirection.Desc);
}
