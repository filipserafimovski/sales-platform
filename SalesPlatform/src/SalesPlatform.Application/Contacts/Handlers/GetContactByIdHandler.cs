using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Contacts.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class GetContactByIdHandler(
        ILogger<GetContactByIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetContactByIdQuery, ContactDto>
    {
        public async Task<ContactDto> Handle(
            GetContactByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            ContactGuards.EnsureCanReadDirectly(currentUser);

            var contact = await repository.Contacts.GetById(query.Id, cancellationToken);
            if (contact == null)
            {
                throw new NotFoundException($"Contact with Id = {query.Id} not found");
            }

            logger.LogInformation(
                "Contact {ContactId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repository.Contacts.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Contact with Id = {query.Id} not found");
        }
    }
}
