using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Products.Commands
{
    public record SoftDeleteProductCommand(long Id) : ICommand;
}
