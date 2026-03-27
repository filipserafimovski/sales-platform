using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class DeactivateEmployeeHandler(
        ILogger<DeactivateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<DeactivateEmployeeCommand>
    {
        public async Task Handle(
            DeactivateEmployeeCommand command,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Employees.Deactivate(command.Id, cancellationToken);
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
