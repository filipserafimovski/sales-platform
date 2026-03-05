using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Handlers
{
    public class GetOrdersByCompanyIdHandler(
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        ICompanyRepository companyRepo
    )
        : IQueryHandler<GetOrdersByCompanyIdQuery, IReadOnlyList<Entities.Order>>
    {
        public async Task<IReadOnlyList<Entities.Order>> Handle(GetOrdersByCompanyIdQuery query)
        {
            var company = await companyRepo.GetById(query.CompanyId);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.CompanyId} not found");
            }
            
            OrderGuards.EnsureCanViewByCompany(currentUser);
            return await orderRepo.GetByCompanyId(query.CompanyId);
        }
    }
}
