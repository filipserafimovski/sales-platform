using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Products.Commands
{
    public record HardDeleteProductCommand(long Id) : ICommand;
}
