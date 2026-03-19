using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Products.Commands
{
    public record DeleteProductCommand(long Id) : ICommand;
}
