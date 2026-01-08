using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Commands;

namespace SalesPlatform.Application.Order.Handlers
{
    public class DeleteOrderHandler(ICurrentUser currentUser, IOrderRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderRepository _repo = repo;

        public async Task Handle(DeleteOrderCommand command)
        {
            OrderGuards.EnsureCanDelete(_currentUser);

            var order = await _repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"Order with Id={command.Id} not found");
            await _repo.Delete(order.Id);
        }
    }
}
