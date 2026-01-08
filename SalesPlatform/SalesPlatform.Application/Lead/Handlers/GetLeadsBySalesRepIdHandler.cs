using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsBySalesRepIdHandler(ICurrentUser currentUser, ILeadRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ILeadRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsBySalesRepIdQuery query)
        {
            LeadGuards.EnsureCanViewBySalesRep(_currentUser, query.SalesRepId);
            return _repo.GetBySalesRepId(query.SalesRepId);
        }
    }
}
