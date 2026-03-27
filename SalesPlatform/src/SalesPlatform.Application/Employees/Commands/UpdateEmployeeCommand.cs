using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Commands
{
    public record UpdateEmployeeCommand(
        long Id,
        string Name,
        string Email,
        EmployeeRole Role,
        long? ManagerId = null,
        long? CurrentProductId = null
    ) : ICommand;
}
