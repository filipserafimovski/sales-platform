using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Orders.Commands
{
    public record HardDeleteOrderCommand(long Id) : ICommand;
}
