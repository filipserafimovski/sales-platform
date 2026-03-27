using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Products.Commands
{
    public record DeleteProductCommand(long Id) : ICommand;
}
