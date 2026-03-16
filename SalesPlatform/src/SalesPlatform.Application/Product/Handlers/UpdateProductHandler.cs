using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Product.Commands;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Product.Handlers
{
    public class UpdateProductHandler(
        ILogger<UpdateProductHandler> logger,
        ICurrentUser currentUser,
        IProductRepository repo
    ) : ICommandHandler<UpdateProductCommand>
    {
        public async Task Handle(UpdateProductCommand command)
        {
            ProductGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.Update(
                new Entities.Product
                {
                    Id = command.Id,
                    Name = command.Name,
                    Description = command.Description,
                    Price = command.Price,
                }
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Product with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Employee {EmployeeId} updated Product {ProductId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
