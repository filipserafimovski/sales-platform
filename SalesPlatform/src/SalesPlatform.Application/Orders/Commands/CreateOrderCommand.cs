using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Orders.Commands
{
    public record CreateOrderCommand(long LeadId, long SalesRepId) : ICommand<long>;
}
