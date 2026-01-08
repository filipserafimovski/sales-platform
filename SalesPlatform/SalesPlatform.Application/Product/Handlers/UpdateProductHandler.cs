using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class UpdateProductHandler(ICurrentUser currentUser, IProductRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IProductRepository _repo = repo;

        public Task Handle(UpdateProductCommand command)
        {
            ProductGuards.EnsureCanUpdate(_currentUser);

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
