using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactsByCompanyIdHandler(ICurrentUser currentUser, IContactRepository repo)
        : IQueryHandler<GetContactsByCompanyIdQuery, IReadOnlyList<Entities.Contact>>
    {
        public Task<IReadOnlyList<Entities.Contact>> Handle(GetContactsByCompanyIdQuery query)
        {
            ContactGuards.EnsureCanReadDirectly(currentUser);
            return repo.GetByCompanyId(query.CompanyId);
        }
    }
}
