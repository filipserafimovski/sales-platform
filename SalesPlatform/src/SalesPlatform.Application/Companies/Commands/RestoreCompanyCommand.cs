using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Companies.Commands
{
    public record RestoreCompanyCommand(long Id) : ICommand;
}
