using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Companies.Commands
{
    public record HardDeleteCompanyCommand(long Id) : ICommand;
}
