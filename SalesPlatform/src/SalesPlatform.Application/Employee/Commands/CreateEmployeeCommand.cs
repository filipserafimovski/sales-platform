using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employee.Commands
{
    public record CreateEmployeeCommand(
        string Name,
        string Email,
        string Password,
        EmployeeRole Role,
        long? ManagerId = null,
        long? CurrentProductId = null
    ) : ICommand<long>;
}
