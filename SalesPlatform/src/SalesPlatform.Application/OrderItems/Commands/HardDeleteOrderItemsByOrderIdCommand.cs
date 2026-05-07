using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.OrderItems.Commands
{
    public record HardDeleteOrderItemsByOrderIdCommand(long OrderId) : ICommand;
}
