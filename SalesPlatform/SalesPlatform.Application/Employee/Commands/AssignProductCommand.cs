using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employee.Commands;

public record AssignProductCommand(
    long SalesRepId,
    long ProductId
) : ICommand;