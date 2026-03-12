using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.OrderItem.Commands
{
    public record DeleteOrderItemsByOrderIdCommand(long OrderId) : ICommand;
}
