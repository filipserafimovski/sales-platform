using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Queries;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class GetOrderItemsByOrderIdHandler(IOrderItemRepository repo)
    {
        private readonly IOrderItemRepository _repo = repo;

        public Task<IReadOnlyList<Entities.OrderItem>> Handle(GetOrderItemsByOrderIdQuery query)
        {
            return _repo.GetByOrderId(query.OrderId);
        }
    }
}
