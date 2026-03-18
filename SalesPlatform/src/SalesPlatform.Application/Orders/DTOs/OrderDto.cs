namespace SalesPlatform.Application.Orders.DTOs;

public sealed class OrderDto
{
    public long Id { get; init; }
    public long LeadId { get; init; }
    public long SalesRepId { get; init; }
    public decimal TotalAmount { get; init; }
    public DateTime CreatedAt { get; init; }
}
