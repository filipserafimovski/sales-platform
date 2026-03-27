using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Orders.Commands
{
    public record CreateOrderCommand(long LeadId) : ICommand<long>;
}
