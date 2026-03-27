using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Orders.Commands
{
    public record DeleteOrderCommand(long Id) : ICommand;
}
