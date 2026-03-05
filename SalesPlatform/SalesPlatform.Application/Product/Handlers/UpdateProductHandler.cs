using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class UpdateProductHandler(ICurrentUser currentUser, IProductRepository repo)
        : ICommandHandler<UpdateProductCommand>
    {
        public Task Handle(UpdateProductCommand command)
        {
            ProductGuards.EnsureCanUpdate(currentUser);

            var product = new Entities.Product
            {
                Id = command.Id,
                Name = command.Name,
                Description = command.Description,
                Price = command.Price
            };

            return repo.Update(product);
        }
    }
}
