using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Employees.Commands
{
    public record DeactivateEmployeeCommand(long Id) : ICommand;
}
