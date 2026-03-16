using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class GetContactByIdHandler(
        ILogger<GetContactByIdHandler> logger,
        ICurrentUser currentUser,
        IContactRepository repo
    ) : IQueryHandler<GetContactByIdQuery, Entities.Contact>
    {
        public async Task<Entities.Contact> Handle(GetContactByIdQuery query)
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
