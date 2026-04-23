using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Orders.DTOs;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetOrdersByCompanyIdQuery(long CompanyId, int Page, int PageSize)
        : IQuery<PagedResult<OrderDto>>;
}
