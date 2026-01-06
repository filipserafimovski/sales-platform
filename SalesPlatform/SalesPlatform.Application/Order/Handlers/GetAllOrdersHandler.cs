using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetAllOrdersHandler(IOrderRepository repo)
    {
        private readonly IOrderRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Order>> Handle(GetAllOrdersQuery query)
        {
            return _repo.GetAll();
        }
    }
}