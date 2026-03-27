using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Products.Handlers
{
    public class UpdateProductHandler(
        ILogger<UpdateProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<UpdateProductCommand>
    {
        public async Task Handle(UpdateProductCommand command, CancellationToken cancellationToken)
        {
            ProductGuards.EnsureCanUpdate(currentUser);

            ProductValidator.Validate(command.Name, command.Price);

            var affectedRows = await repository.Products.Update(
                new Product
                {
                    Id = command.Id,
                    Name = command.Name,
                    Description = command.Description,
                    Price = command.Price,
                },
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Product with Id = {command.Id} not found");
            }

            await HandlerHelpers.InvalidateCachedProductsCollection(cache, cancellationToken);

            logger.LogInformation(
                "Employee {EmployeeId} updated Product {ProductId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
