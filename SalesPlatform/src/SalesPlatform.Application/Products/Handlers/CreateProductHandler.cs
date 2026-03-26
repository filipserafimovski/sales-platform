using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Products.Handlers
{
    public class CreateProductHandler(
        ILogger<CreateProductHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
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

            logger.LogInformation(
                "Employee {EmployeeId} created Product {ProductId}",
                currentUser.EmployeeId,
                productId
            );

            return productId;
        }
    }
}
