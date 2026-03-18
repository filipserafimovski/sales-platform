namespace SalesPlatform.Application.OrderItems.DTOs;

public class OrderItemDto
{
    public long Id { get; init; }
    public long OrderId { get; init; }
    public string ProductName { get; init; } = null!;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public int DiscountPercent { get; init; }
    public decimal LineTotal { get; init; }
}
