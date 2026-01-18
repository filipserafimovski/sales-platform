using SalesPlatform.Domain.Validation;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class CreateProductHandler(ICurrentUser currentUser, IProductRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IProductRepository _repo = repo;

        public Task<long> Handle(CreateProductCommand command)
        {
            ProductGuards.EnsureCanCreate(_currentUser);

            ProductValidator.Validate(
                command.Name,
                command.Price
            );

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
