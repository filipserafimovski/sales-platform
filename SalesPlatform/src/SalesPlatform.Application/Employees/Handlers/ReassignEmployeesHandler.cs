using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Authorization;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers;

public class ReassignEmployeesHandler(
    ILogger<ReassignEmployeesHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    ICache cache
) : ICommandHandler<ReassignEmployeesCommand>
{
    public async Task Handle(ReassignEmployeesCommand command, CancellationToken cancellationToken)
    {
        AuthorizationGuard.RequireAdmin(currentUser);

        var fromManager =
            await repository.Employees.GetById(command.FromManagerId, cancellationToken)
            ?? throw new NotFoundException($"Manager {command.FromManagerId} not found");

        var toManager =
            await repository.Employees.GetById(command.ToManagerId, cancellationToken)
            ?? throw new NotFoundException($"Manager {command.ToManagerId} not found");

        if (fromManager.Role != EmployeeRole.SalesManager)
        {
            throw new InvalidOperationException("Source employee is not a manager.");
        }

        if (toManager.Role != EmployeeRole.SalesManager)
        {
            throw new InvalidOperationException("Target employee is not a manager.");
        }

        var count = await repository.Employees.ReassignManager(
            command.FromManagerId,
            command.ToManagerId,
            cancellationToken
        );

        await HandlerHelpers.InvalidateCachedEmployeeCollections(
            cache,
            cancellationToken,
            [command.FromManagerId, command.ToManagerId],
            true
        );

        logger.LogInformation(
            "Reassigned {Count} employees from manager {From} to {To}",
            count,
            command.FromManagerId,
            command.ToManagerId
        );
    }
}
