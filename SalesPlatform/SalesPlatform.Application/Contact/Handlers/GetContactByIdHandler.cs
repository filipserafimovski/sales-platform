using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactByIdHandler(ICurrentUser currentUser, IContactRepository repo)
        : IQueryHandler<GetContactByIdQuery, Entities.Contact>
    {
        public async Task<Entities.Contact> Handle(GetContactByIdQuery query)
        {
            ContactGuards.EnsureCanReadDirectly(currentUser);
            
            var contact = await repo.GetById(query.Id);

            return contact ?? throw new NotFoundException($"Contact with Id = {query.Id} not found");
        }
    }
}
