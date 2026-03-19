namespace SalesPlatform.Application.Orders.DTOs;

public sealed class OrderDto
{
    public long Id { get; init; }
    public string LeadName { get; init; } = null!;
    public string LeadEmail { get; init; } = null!;
    public long SalesRepId { get; init; }
    public string SalesRepName { get; init; } = null!;
    public decimal TotalAmount { get; init; }
    public DateTime CreatedAt { get; init; }
}
