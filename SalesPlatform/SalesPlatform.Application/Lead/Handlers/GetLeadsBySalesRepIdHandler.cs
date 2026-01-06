using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsBySalesRepIdHandler(ILeadRepository repo)
    {
        private readonly ILeadRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsBySalesRepIdQuery query)
        {
            return _repo.GetBySalesRepId(query.SalesRepId);
        }
    }
}
