using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItem.Queries
{
    public record GetOrderItemsByOrderIdQuery(long OrderId)
        : IQuery<IReadOnlyList<Domain.Entities.OrderItem>>;
}
