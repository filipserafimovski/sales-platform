using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactsByCompanyIdHandler(IContactRepository repo)
    {
        private readonly IContactRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Contact>> Handle(GetContactsByCompanyIdQuery query)
        {
            return _repo.GetByCompanyId(query.CompanyId);
        }
    }
}
