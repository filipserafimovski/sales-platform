using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Orders.Commands
{
    public record UpdateOrderLockCommand(long Id, bool IsLocked) : ICommand;
}
