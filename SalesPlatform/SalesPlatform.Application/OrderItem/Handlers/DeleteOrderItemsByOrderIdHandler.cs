using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.OrderItem.Commands;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class DeleteOrderItemsByOrderIdHandler(IOrderItemRepository repo)
    {
        private readonly IOrderItemRepository _repo = repo;

        public Task Handle(DeleteOrderItemsByOrderIdCommand command)
        {
            return _repo.DeleteByOrderId(command.OrderId);
        }
    }
}
