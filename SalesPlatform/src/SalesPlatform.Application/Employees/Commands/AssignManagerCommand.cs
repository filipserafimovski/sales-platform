using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employees.Commands;

public record AssignManagerCommand(long EmployeeId, long ManagerId) : ICommand;
