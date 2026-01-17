namespace SalesPlatform.Application.Order.Commands
{
    public record CreateOrderCommand(long LeadId, long SalesRepId, decimal TotalAmount);
}
