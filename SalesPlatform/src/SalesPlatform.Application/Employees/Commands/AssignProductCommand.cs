using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Employees.Commands;

public record AssignProductCommand(long EmployeeId, long ProductId) : ICommand;
