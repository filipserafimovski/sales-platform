using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employee.Commands
{
    public record CreateEmployeeCommand(
        string Name,
        string Email,
        EmployeeRole Role,
        long? ManagerId = null,
        long? CurrentProductId = null
    );
}
