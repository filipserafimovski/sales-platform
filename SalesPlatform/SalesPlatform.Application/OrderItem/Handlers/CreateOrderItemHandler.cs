using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.OrderItem.Commands;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class CreateOrderItemHandler(IOrderItemRepository repo)
    {
        private readonly IOrderItemRepository _repo = repo;

        public Task<long> Handle(CreateOrderItemCommand command)
        {
            var item = new Entities.OrderItem
            {
                OrderId = command.OrderId,
                ProductId = command.ProductId,
                Quantity = command.Quantity,
                UnitPrice = command.UnitPrice,
                DiscountPercent = command.DiscountPercent,
                CreatedAt = DateTime.UtcNow
            };

            return _repo.Create(item);
        }
    }
}
