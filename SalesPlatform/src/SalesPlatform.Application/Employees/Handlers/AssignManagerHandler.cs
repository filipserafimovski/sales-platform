using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class AssignManagerHandler(
        ILogger<AssignManagerHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<AssignManagerCommand>
    {
        public async Task Handle(AssignManagerCommand command, CancellationToken cancellationToken)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var manager = await repo.GetById(command.ManagerId, cancellationToken);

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

            var affectedRows = await repo.AssignManager(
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
