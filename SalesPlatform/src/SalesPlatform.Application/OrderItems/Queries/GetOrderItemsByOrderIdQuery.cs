using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItems.Queries
{
    public record GetOrderItemsByOrderIdQuery(long OrderId)
        : IQuery<IReadOnlyList<Domain.Entities.OrderItem>>;
}
