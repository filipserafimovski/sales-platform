using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Order.Commands
{
    public record DeleteOrderCommand(long Id) : ICommand;
}
