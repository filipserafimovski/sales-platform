using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Commands;

namespace SalesPlatform.Application.Order.Handlers
{
    public class DeleteOrderHandler(ICurrentUser currentUser, IOrderRepository repo)
        : ICommandHandler<DeleteOrderCommand>
    {
        public async Task Handle(DeleteOrderCommand command)
        {
            OrderGuards.EnsureCanDelete(currentUser);

            var order = await repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"Order with Id = {command.Id} not found");
            
            await repo.Delete(order.Id);
        }
    }
}
