using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Employees.Commands;

public record AssignManagerCommand(long EmployeeId, long ManagerId) : ICommand;
