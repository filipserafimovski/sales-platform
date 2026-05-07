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
    public class RestoreProductHandler(
        ILogger<RestoreProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<RestoreProductCommand>
    {
        public async Task Handle(RestoreProductCommand command, CancellationToken cancellationToken)
        {
            ProductGuards.EnsureCanDelete(currentUser);

            _ =
                await repository.Products.GetById(command.Id, cancellationToken, deletedOnly: true)
                ?? throw new NotFoundException($"Deleted product with Id = {command.Id} not found");

            var affectedRows = await repository.Products.Restore(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Deleted product with Id = {command.Id} not found");
            }

            await HandlerHelpers.InvalidateCachedProductsCollection(cache, cancellationToken);

            logger.LogInformation(
                "Employee {EmployeeId} restored product {ProductId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
