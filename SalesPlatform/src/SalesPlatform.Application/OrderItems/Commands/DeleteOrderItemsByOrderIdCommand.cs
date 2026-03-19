using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItems.Commands
{
    public record DeleteOrderItemsByOrderIdCommand(long OrderId) : ICommand;
}
