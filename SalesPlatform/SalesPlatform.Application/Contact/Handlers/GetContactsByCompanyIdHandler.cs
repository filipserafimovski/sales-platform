using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactsByCompanyIdHandler(ICurrentUser currentUser, IContactRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IContactRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Contact>> Handle(GetContactsByCompanyIdQuery query)
        {
            ContactGuards.EnsureCanReadDirectly(_currentUser);
            return _repo.GetByCompanyId(query.CompanyId);
        }
    }
}
