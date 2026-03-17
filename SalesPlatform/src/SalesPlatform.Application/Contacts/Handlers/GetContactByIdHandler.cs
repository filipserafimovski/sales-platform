using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contacts.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class GetContactByIdHandler(
        ILogger<GetContactByIdHandler> logger,
        ICurrentUser currentUser,
        IContactRepository repo
    ) : IQueryHandler<GetContactByIdQuery, Contact>
    {
        public async Task<Contact> Handle(GetContactByIdQuery query)
        {
            ContactGuards.EnsureCanReadDirectly(currentUser);

            var contact = await repo.GetById(query.Id);
            if (contact == null)
            {
                throw new NotFoundException($"Contact with Id = {query.Id} not found");
            }

            logger.LogInformation(
                "Contact {ContactId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return contact;
        }
    }
}
