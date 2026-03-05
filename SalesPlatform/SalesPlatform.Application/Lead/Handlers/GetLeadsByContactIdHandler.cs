using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Queries;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class GetLeadsByContactIdHandler(ICurrentUser currentUser, ILeadRepository repo)
        : IQueryHandler<GetLeadsByContactIdQuery, IReadOnlyList<Entities.Lead>>
    {
        public Task<IReadOnlyList<Entities.Lead>> Handle(GetLeadsByContactIdQuery query)
        {
            LeadGuards.EnsureCanViewByContact(currentUser);
            return repo.GetByContactId(query.ContactId);
        }
    }
}
