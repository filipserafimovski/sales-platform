using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrdersByCompanyIdHandler(IOrderRepository repo)
    {
        private readonly IOrderRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Order>> Handle(GetOrdersByCompanyIdQuery query)
        {
            return _repo.GetByCompanyId(query.CompanyId);
        }
    }
}
