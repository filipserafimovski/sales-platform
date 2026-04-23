using SalesPlatform.Application.Common.Pagination;

namespace SalesPlatform.API.Extensions;

public static class PaginationHttpExtensions
{
    public static void AddPaginationHeaders<T>(this HttpResponse response, PagedResult<T> result)
    {
        response.Headers.Append("X-Page", result.Page.ToString());
        response.Headers.Append("X-Page-Size", result.PageSize.ToString());
        response.Headers.Append("X-Total-Count", result.TotalCount.ToString());
        response.Headers.Append("X-Total-Pages", result.TotalPages.ToString());
    }
}
