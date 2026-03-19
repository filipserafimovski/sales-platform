using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers;

public class ReassignEmployeesHandler(
    ILogger<ReassignEmployeesHandler> logger,
    IEmployeeRepository repo
) : ICommandHandler<ReassignEmployeesCommand>
{
    public async Task Handle(ReassignEmployeesCommand command)
    {
        var fromManager =
            await repo.GetById(command.FromManagerId)
            ?? throw new NotFoundException($"Manager {command.FromManagerId} not found");

        var toManager =
            await repo.GetById(command.ToManagerId)
            ?? throw new NotFoundException($"Manager {command.ToManagerId} not found");

        if (fromManager.Role != EmployeeRole.SalesManager)
        {
            throw new InvalidOperationException("Source employee is not a manager.");
        }

        if (toManager.Role != EmployeeRole.SalesManager)
        {
            throw new InvalidOperationException("Target employee is not a manager.");
        }

        var count = await repo.ReassignManager(command.FromManagerId, command.ToManagerId);

        logger.LogInformation(
            "Reassigned {Count} employees from manager {From} to {To}",
            count,
            command.FromManagerId,
            command.ToManagerId
        );
    }
}
