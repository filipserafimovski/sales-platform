using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Companies.Commands
{
    public record DeleteCompanyCommand(long Id) : ICommand;
}
