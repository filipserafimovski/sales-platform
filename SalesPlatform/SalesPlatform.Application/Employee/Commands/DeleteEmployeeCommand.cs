using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employee.Commands
{
    public record DeleteEmployeeCommand(long Id) : ICommand;
}
