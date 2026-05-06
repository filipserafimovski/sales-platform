using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Orders.Commands
{
    public record RestoreOrderCommand(long Id) : ICommand;
}
