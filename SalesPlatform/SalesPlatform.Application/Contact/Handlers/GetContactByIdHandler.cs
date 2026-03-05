using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactByIdHandler(ICurrentUser currentUser, IContactRepository repo)
        : IQueryHandler<GetContactByIdQuery, Entities.Contact?>
    {
        public Task<Entities.Contact?> Handle(GetContactByIdQuery query)
        {
            ContactGuards.EnsureCanReadDirectly(currentUser);
            return repo.GetById(query.Id);
        }
    }
}
