using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class AssignManagerHandler(
        ILogger<AssignManagerHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<AssignManagerCommand>
    {
        public async Task Handle(AssignManagerCommand command)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.AssignManager(command.EmployeeId, command.ManagerId);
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
