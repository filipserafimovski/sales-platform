using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactByIdHandler(IContactRepository repo)
    {
        private readonly IContactRepository _repo = repo;

        public Task<Entities.Contact?> Handle(GetContactByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }
}
