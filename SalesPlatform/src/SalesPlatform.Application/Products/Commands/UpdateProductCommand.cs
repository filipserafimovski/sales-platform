using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Products.Commands
{
    public record UpdateProductCommand(long Id, string Name, string? Description, decimal Price)
        : ICommand;
}
