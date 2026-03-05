using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrdersByCompanyIdHandler(ICurrentUser currentUser, IOrderRepository repo)
        : IQueryHandler<GetOrdersByCompanyIdQuery, IReadOnlyList<Entities.Order>>
    {
        public Task<IReadOnlyList<Entities.Order>> Handle(GetOrdersByCompanyIdQuery query)
        {
            OrderGuards.EnsureCanViewByCompany(currentUser);
            return repo.GetByCompanyId(query.CompanyId);
        }
    }
}
