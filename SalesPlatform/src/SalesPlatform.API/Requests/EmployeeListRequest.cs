namespace SalesPlatform.API.Requests;

public sealed class EmployeeListRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    public int Page { get; init; } = DefaultPage;
    public int PageSize { get; init; } = DefaultPageSize;
    public string? Search { get; init; }

    public int GetNormalizedPage() => Math.Max(Page, DefaultPage);

    public int GetNormalizedPageSize() => Math.Clamp(PageSize, 1, MaxPageSize);

    public string? GetNormalizedSearch() =>
        string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
}
