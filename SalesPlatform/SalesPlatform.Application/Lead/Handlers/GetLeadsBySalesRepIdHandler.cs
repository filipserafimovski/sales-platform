using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Lead.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsBySalesRepIdHandler(
        ICurrentUser currentUser,
        ILeadRepository leadRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetLeadsBySalesRepIdQuery, IReadOnlyList<Entities.Lead>>
    {
        public async Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsBySalesRepIdQuery query)
        {
            var salesRep = await employeeRepo.GetById(query.SalesRepId);
            if (salesRep == null)
            {
                throw new NotFoundException($"SalesRep with Id = {query.SalesRepId} not found");
            }
            
            LeadGuards.EnsureCanViewBySalesRep(currentUser, query.SalesRepId);
            
            return await leadRepo.GetBySalesRepId(query.SalesRepId);
        }
    }
}
