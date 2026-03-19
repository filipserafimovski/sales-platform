using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employees.Commands;

public record ReassignEmployeesCommand(long FromManagerId, long ToManagerId) : ICommand;
