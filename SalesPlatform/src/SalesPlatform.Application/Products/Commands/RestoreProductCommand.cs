using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Products.Commands
{
    public record RestoreProductCommand(long Id) : ICommand;
}
