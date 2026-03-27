using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Products.Handlers
{
    public class CreateProductHandler(
        ILogger<CreateProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<CreateProductCommand, long>
    {
        public async Task<long> Handle(
            CreateProductCommand command,
            CancellationToken cancellationToken
        )
        {
            ProductGuards.EnsureCanCreate(currentUser);

            ProductValidator.Validate(command.Name, command.Price);

            var product = new Product
            {
                Name = command.Name,
                Description = command.Description,
                Price = command.Price,
                CreatedAt = DateTime.UtcNow,
            };

            var productId = await repository.Products.Create(product, cancellationToken);

            await HandlerHelpers.InvalidateCachedProductsCollection(cache, cancellationToken);

            logger.LogInformation(
                "Employee {EmployeeId} created Product {ProductId}",
                currentUser.EmployeeId,
                productId
            );

            return productId;
        }
    }
}
