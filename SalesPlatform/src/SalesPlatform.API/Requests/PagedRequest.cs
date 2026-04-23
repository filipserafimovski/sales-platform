namespace SalesPlatform.API.Requests;

public sealed class PagedRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    public int Page { get; init; } = DefaultPage;
    public int PageSize { get; init; } = DefaultPageSize;

    public int GetNormalizedPage() => Math.Max(Page, DefaultPage);

    public int GetNormalizedPageSize() => Math.Clamp(PageSize, 1, MaxPageSize);
}
