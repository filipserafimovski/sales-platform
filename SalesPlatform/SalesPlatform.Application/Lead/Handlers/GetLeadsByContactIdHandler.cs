using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsByContactIdHandler(ICurrentUser currentUser, ILeadRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ILeadRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsByContactIdQuery query)
        {
            LeadGuards.EnsureCanViewByContact(_currentUser);
            return _repo.GetByContactId(query.ContactId);
        }
    }
}
