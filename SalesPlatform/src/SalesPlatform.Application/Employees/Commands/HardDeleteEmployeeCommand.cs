using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Employees.Commands
{
    public record HardDeleteEmployeeCommand(long Id) : ICommand;
}
