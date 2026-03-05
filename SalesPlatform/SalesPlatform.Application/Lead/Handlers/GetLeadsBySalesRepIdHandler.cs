using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsBySalesRepIdHandler(ICurrentUser currentUser, ILeadRepository repo)
        : IQueryHandler<GetLeadsBySalesRepIdQuery, IReadOnlyList<Entities.Lead>>
    {
        public Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsBySalesRepIdQuery query)
        {
            LeadGuards.EnsureCanViewBySalesRep(currentUser, query.SalesRepId);
            return repo.GetBySalesRepId(query.SalesRepId);
        }
    }
}
