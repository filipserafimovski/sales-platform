using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Commands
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
