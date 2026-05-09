using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Orders.DTOs;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetAllOrdersQuery(
        int Page,
        int PageSize,
        long? SalesRepId = null,
        long? ManagerId = null,
        long? LeadId = null,
        string? Search = null,
        string? SortBy = null,
        SortDirection SortDirection = SortDirection.Desc
    ) : IQuery<PagedResult<OrderDto>>;
}
