using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Order.Commands
{
    public record CreateOrderCommand(long LeadId, long SalesRepId)
        : ICommand<long>;
}
