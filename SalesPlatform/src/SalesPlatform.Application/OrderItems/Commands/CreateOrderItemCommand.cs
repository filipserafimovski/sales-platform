using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItems.Commands
{
    public record CreateOrderItemCommand(
        long OrderId,
        long ProductId,
        int Quantity,
        int DiscountPercent
    ) : ICommand<long>;
}
