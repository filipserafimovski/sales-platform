using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class AssignManagerHandler(
        ILogger<AssignManagerHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<AssignManagerCommand>
    {
        public async Task Handle(AssignManagerCommand command, CancellationToken cancellationToken)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var manager = await repository.Employees.GetById(command.ManagerId, cancellationToken);

            if (manager == null)
            {
                throw new NotFoundException($"Employee with Id = {command.ManagerId} not found");
            }

            if (manager.Role != EmployeeRole.SalesManager)
            {
                throw new InvalidOperationException(
                    $"Employee {command.ManagerId} is not a manager"
                );
            }

            var affectedRows = await repository.Employees.AssignManager(
                command.EmployeeId,
                command.ManagerId,
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.EmployeeId} not found");
            }

            logger.LogInformation(
                "Assigned manager {ManagerId} to employee {EmployeeId}",
                command.ManagerId,
                command.EmployeeId
            );
        }
    }
}
