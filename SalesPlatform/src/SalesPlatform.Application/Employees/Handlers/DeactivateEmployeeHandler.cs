using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class DeactivateEmployeeHandler(
        ILogger<DeactivateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<DeactivateEmployeeCommand>
    {
        public async Task Handle(
            DeactivateEmployeeCommand command,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var employee =
                await repository.Employees.GetById(command.Id, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {command.Id} not found");

            if (employee.Role == EmployeeRole.SalesManager)
            {
                var managedEmployees = await repository.Employees.GetByManagerId(
                    employee.Id,
                    1,
                    1,
                    cancellationToken
                );

                if (managedEmployees.TotalCount > 0)
                {
                    throw new BusinessRuleException(
                        "Manager cannot be deactivated while active sales reps still report to them."
                    );
                }
            }

            var affectedRows = await repository.Employees.Deactivate(
                employee.Id,
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException(
                    $"Employee with Id = {employee.Id} could not be deactivated"
                );
            }

            await HandlerHelpers.InvalidateCachedEmployeeCollections(
                cache,
                cancellationToken,
                employee.ManagerId is not null ? [employee.ManagerId.Value] : [],
                true
            );

            logger.LogInformation(
                "Employee {EmployeeId} deactivated employee {TargetEmployeeId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
