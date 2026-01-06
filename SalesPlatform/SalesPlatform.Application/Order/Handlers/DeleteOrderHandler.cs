using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Order.Commands;

namespace SalesPlatform.Application.Order.Handlers
{
    public class DeleteOrderHandler(IOrderRepository repo)
    {
        private readonly IOrderRepository _repo = repo;

        public async Task Handle(DeleteOrderCommand command)
        {
            var order = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Order not found");
            await _repo.Delete(order.Id);
        }
    }
}
