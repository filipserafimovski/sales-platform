using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class ReactivateEmployeeHandler(
        ILogger<ReactivateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<ReactivateEmployeeCommand>
    {
        public async Task Handle(
            ReactivateEmployeeCommand command,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var employee =
                await repository.Employees.GetInactiveById(command.Id, cancellationToken)
                ?? throw new NotFoundException(
                    $"Inactive employee with Id = {command.Id} not found"
                );

            var affectedRows = await repository.Employees.Reactivate(
                employee.Id,
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException(
                    $"Inactive employee with Id = {employee.Id} could not be reactivated"
                );
            }

            await HandlerHelpers.InvalidateCachedEmployeeCollections(
                cache,
                cancellationToken,
                employee.ManagerId is not null ? [employee.ManagerId.Value] : [],
                true
            );

            logger.LogInformation(
                "Employee {EmployeeId} reactivated employee {TargetEmployeeId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
