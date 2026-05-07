using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Orders.Commands
{
    public record SoftDeleteOrderCommand(long Id) : ICommand;
}
