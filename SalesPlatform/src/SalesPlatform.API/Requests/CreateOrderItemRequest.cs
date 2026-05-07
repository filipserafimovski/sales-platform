namespace SalesPlatform.API.Requests;

public record CreateOrderItemRequest(
    long OrderId,
    long ProductId,
    int Quantity,
    int DiscountPercent
);
