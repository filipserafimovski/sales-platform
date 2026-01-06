using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrderByIdHandler(IOrderRepository repo)
    {
        private readonly IOrderRepository _repo = repo;

        public Task<Entities.Order?> Handle(GetOrderByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }
}
