using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employee.Commands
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
