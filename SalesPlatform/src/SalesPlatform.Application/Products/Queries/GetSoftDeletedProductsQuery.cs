using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Products.DTOs;

namespace SalesPlatform.Application.Products.Queries
{
    public record GetSoftDeletedProductsQuery(int Page, int PageSize, string? Search = null)
        : IQuery<PagedResult<ProductDto>>;
}
