using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employees.Commands;

public record AssignProductCommand(long EmployeeId, long ProductId) : ICommand;
