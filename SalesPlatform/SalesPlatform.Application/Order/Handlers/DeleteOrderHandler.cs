using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order.Commands;

namespace SalesPlatform.Application.Order.Handlers
{
    public class DeleteOrderHandler(ICurrentUser currentUser, IOrderRepository repo)
        : ICommandHandler<DeleteOrderCommand>
    {
        public async Task Handle(DeleteOrderCommand command)
        {
            OrderGuards.EnsureCanDelete(currentUser);
            
            var affectedRows = await repo.Delete(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Order with Id = {command.Id} was not found");
            }
        }
    }
}
