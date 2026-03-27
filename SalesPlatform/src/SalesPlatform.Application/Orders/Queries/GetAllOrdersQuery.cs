using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Orders.DTOs;

namespace SalesPlatform.Application.Orders.Queries
{
    public record GetAllOrdersQuery() : IQuery<IReadOnlyList<OrderDto>>;
}
