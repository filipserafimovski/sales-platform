namespace SalesPlatform.Application.Orders.DTOs;

public sealed class OrderDto
{
    public long Id { get; init; }
    public long SalesRepId { get; init; }
    public string LeadName { get; init; } = null!;
    public string LeadEmail { get; init; } = null!;
    public string SalesRepName { get; init; } = null!;
    public decimal TotalAmount { get; init; }
    public bool IsLocked { get; init; }
    public DateTime CreatedAt { get; init; }
}
