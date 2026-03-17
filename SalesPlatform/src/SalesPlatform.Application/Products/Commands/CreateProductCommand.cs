using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Products.Commands
{
    public record CreateProductCommand(string Name, string? Description, decimal Price)
        : ICommand<long>;
}
