using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employee.Commands;

public record AssignManagerCommand(
    long EmployeeId,
    long ManagerId
) : ICommand;