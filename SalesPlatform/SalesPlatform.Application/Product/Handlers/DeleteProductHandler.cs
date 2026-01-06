using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class DeleteProductHandler(IProductRepository repo)
    {
        private readonly IProductRepository _repo = repo;

        public Task Handle(DeleteProductCommand command)
        {
            return _repo.Delete(command.Id);
        }
    }
}
