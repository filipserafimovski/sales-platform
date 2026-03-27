using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.OrderItems.DTOs;

namespace SalesPlatform.Application.OrderItems.Queries
{
    public record GetOrderItemsByOrderIdQuery(long OrderId) : IQuery<IReadOnlyList<OrderItemDto>>;
}
