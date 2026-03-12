using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employee.Commands
{
    public record DeactivateEmployeeCommand(long Id) : ICommand;
}
