using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Product.Commands;

namespace SalesPlatform.Application.Product.Handlers
{
    public class DeleteProductHandler(ICurrentUser currentUser, IProductRepository repo)
        : ICommandHandler<DeleteProductCommand>
    {
        public async Task Handle(DeleteProductCommand command)
        {
            ProductGuards.EnsureCanDelete(currentUser);
            
            var affectedRows = await repo.Delete(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Product with Id = {command.Id} not found");
            }
        }
    }
}
