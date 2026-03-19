using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class DeactivateEmployeeHandler(
        ILogger<DeactivateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<DeactivateEmployeeCommand>
    {
        public async Task Handle(DeactivateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repo.Deactivate(command.Id);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Employee {EmployeeId} deactivated employee {TargetEmployeeId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
