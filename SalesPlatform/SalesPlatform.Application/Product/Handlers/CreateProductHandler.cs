using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class CreateProductHandler(IProductRepository repo)
    {
        private readonly IProductRepository _repo = repo;

        public Task<long> Handle(CreateProductCommand command)
        {
            var product = new Entities.Product
            {
                Name = command.Name,
                Description = command.Description,
                Price = command.Price,
                CreatedAt = DateTime.UtcNow
            };

            return _repo.Create(product);
        }
    }
}
