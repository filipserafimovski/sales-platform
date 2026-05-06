using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Orders.DTOs;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetSoftDeletedOrdersQuery(int Page, int PageSize, string? Search = null)
        : IQuery<PagedResult<OrderDto>>;
}
