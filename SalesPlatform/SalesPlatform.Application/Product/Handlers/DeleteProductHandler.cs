using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class DeleteProductHandler(ICurrentUser currentUser, IProductRepository repo)
        : ICommandHandler<DeleteProductCommand>
    {
        public Task Handle(DeleteProductCommand command)
        {
            ProductGuards.EnsureCanDelete(currentUser);
            return repo.Delete(command.Id);
        }
    }
}
