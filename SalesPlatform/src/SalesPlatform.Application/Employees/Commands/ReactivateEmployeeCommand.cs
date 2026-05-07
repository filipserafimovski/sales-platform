using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Employees.Commands
{
    public record ReactivateEmployeeCommand(long Id) : ICommand;
}
