using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Company.Commands
{
    public record DeleteCompanyCommand(long Id) : ICommand;
}
