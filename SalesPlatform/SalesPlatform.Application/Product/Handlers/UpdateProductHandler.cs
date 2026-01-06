using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class UpdateProductHandler(IProductRepository repo)
    {
        private readonly IProductRepository _repo = repo;

        public Task Handle(UpdateProductCommand command)
        {
            var product = new Entities.Product
            {
                Id = command.Id,
                Name = command.Name,
                Description = command.Description,
                Price = command.Price
            };

            return _repo.Update(product);
        }
    }
}
