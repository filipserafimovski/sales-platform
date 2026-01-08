using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrdersByCompanyIdHandler(ICurrentUser currentUser, IOrderRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Order>> Handle(GetOrdersByCompanyIdQuery query)
        {
            OrderGuards.EnsureCanViewByCompany(_currentUser);
            return _repo.GetByCompanyId(query.CompanyId);
        }
    }
}
