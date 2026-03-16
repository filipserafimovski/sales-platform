using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Commands;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Domain.Validation;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Product.Handlers
{
    public class CreateProductHandler(
        ILogger<CreateProductHandler> logger,
        ICurrentUser currentUser,
        IProductRepository repo
    ) : ICommandHandler<CreateProductCommand, long>
    {
        public Task<long> Handle(CreateProductCommand command)
        {
            ProductGuards.EnsureCanCreate(currentUser);

            ProductValidator.Validate(command.Name, command.Price);

            var product = new Entities.Product
            {
                Name = command.Name,
                Description = command.Description,
                Price = command.Price,
                CreatedAt = DateTime.UtcNow,
            };

            var productId = repo.Create(product);

            logger.LogInformation(
                "Employee {EmployeeId} created Product {ProductId}",
                currentUser.EmployeeId,
                productId
            );

            return productId;
        }
    }
}
