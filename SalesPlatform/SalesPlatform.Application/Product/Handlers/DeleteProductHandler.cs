using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class DeleteProductHandler(ICurrentUser _currentUser, IProductRepository repo)
    {
        private readonly ICurrentUser _currentUser = _currentUser;
        private readonly IProductRepository _repo = repo;

        public Task Handle(DeleteProductCommand command)
        {
            ProductGuards.EnsureCanDelete(_currentUser);
            return _repo.Delete(command.Id);
        }
    }
}
