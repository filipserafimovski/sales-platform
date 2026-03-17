using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Orders.Commands
{
    public record DeleteOrderCommand(long Id) : ICommand;
}
