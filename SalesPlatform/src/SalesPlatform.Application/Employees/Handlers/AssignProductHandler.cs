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
    public class AssignProductHandler(
        ILogger<AssignProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<AssignProductCommand>
    {
        public async Task Handle(AssignProductCommand command, CancellationToken cancellationToken)
        {
            var product = await repository.Products.GetById(command.ProductId, cancellationToken);
            if (product == null)
            {
                throw new NotFoundException($"Product with Id = {command.ProductId} not found");
            }

            var employee = await repository.Employees.GetById(
                command.EmployeeId,
                cancellationToken
            );
            if (employee == null)
            {
                throw new NotFoundException($"Employee with Id = {command.EmployeeId} not found");
            }

            if (employee.Role != EmployeeRole.SalesRep)
            {
                throw new BusinessRuleException("Only sales reps can be assigned products.");
            }

            if (currentUser.Role == EmployeeRole.SalesManager)
            {
                var isManaged = await repository.Employees.IsManagedBy(
                    employee.Id,
                    currentUser.EmployeeId,
                    cancellationToken
                );
                if (!isManaged)
                {
                    throw new ForbiddenException(
                        "You can only assign products to your direct reports."
                    );
                }
            }
            else
            {
                EmployeeGuards.EnsureCanUpdate(currentUser);
            }

            var affectedRows = await repository.Employees.AssignProduct(
                command.EmployeeId,
                command.ProductId,
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.EmployeeId} not found");
            }

            await HandlerHelpers.InvalidateCachedEmployeeCollections(
                cache,
                cancellationToken,
                employee.ManagerId is not null ? [employee.ManagerId.Value] : [],
                true
            );

            logger.LogInformation(
                "Assigned product {ProductId} to employee {EmployeeId}",
                command.ProductId,
                command.EmployeeId
            );
        }
    }
}
