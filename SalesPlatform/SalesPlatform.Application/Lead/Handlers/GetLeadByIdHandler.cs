using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadByIdHandler(ICurrentUser currentUser, ILeadRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ILeadRepository _repo = repo;

        public async Task<Entities.Lead?> Handle(GetLeadByIdQuery query)
        {
            var lead = await _repo.GetById(query.Id) ?? throw new InvalidOperationException($"Lead with Id={query.Id} not found");

            LeadGuards.EnsureCanViewLead(_currentUser, lead);

            return lead;
        }
    }
}
