using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Queries;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadByIdHandler(ILeadRepository repo)
    {
        private readonly ILeadRepository _repo = repo;

        public Task<Entities.Lead?> Handle(GetLeadByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }
}
