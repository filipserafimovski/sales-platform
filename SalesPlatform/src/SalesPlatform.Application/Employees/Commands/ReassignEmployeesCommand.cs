using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Employees.Commands;

public record ReassignEmployeesCommand(long FromManagerId, long ToManagerId) : ICommand;
