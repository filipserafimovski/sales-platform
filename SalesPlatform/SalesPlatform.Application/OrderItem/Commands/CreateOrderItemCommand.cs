namespace SalesPlatform.Application.OrderItem.Commands
{
    public record CreateOrderItemCommand(
        long OrderId,
        long ProductId,
        int Quantity,
        decimal UnitPrice,
        int DiscountPercent
    );
}
