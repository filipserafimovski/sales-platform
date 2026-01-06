namespace SalesPlatform.Application.Order.Commands
{
    public record CreateOrderCommand(long CompanyId, long SalesRepId, decimal TotalAmount);
}
