using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Commands;

namespace SalesPlatform.Application.Products.Handlers
{
    public class SoftDeleteProductHandler(
        ILogger<SoftDeleteProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<SoftDeleteProductCommand>
    {
        public async Task Handle(
            SoftDeleteProductCommand command,
            CancellationToken cancellationToken
        )
        {
            ProductGuards.EnsureCanDelete(currentUser);

            var product = await repository.Products.GetById(command.Id, cancellationToken);
            if (product == null)
            {
                throw new NotFoundException($"Product with Id = {command.Id} not found");
            }

            var assignedEmployeeCount = await repository.Employees.CountAssignedToProduct(
                command.Id,
                cancellationToken
            );
            if (assignedEmployeeCount > 0)
            {
                throw new BusinessRuleException(
                    $"Product cannot be deleted while assigned to {assignedEmployeeCount} active employee(s)."
                );
            }

            var affectedRows = await repository.Products.SoftDelete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Product with Id = {command.Id} not found");
            }

            await HandlerHelpers.InvalidateCachedProductsCollection(cache, cancellationToken);

            logger.LogInformation(
                "Employee {EmployeeId} deleted product {ProductId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
