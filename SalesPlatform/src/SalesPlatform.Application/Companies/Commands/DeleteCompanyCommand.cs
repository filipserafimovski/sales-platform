using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Companies.Commands
{
    public record DeleteCompanyCommand(long Id) : ICommand;
}
