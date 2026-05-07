using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Companies.Commands
{
    public record SoftDeleteCompanyCommand(long Id) : ICommand;
}
