using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class UpdateContactHandler(
        ILogger<UpdateContactHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<UpdateContactCommand>
    {
        public async Task Handle(UpdateContactCommand command, CancellationToken cancellationToken)
        {
            var normalizedPhone = ContactValidator.Validate(
                command.Name,
                command.Email,
                command.Phone
            );

            ContactGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repository.Contacts.Update(
                new Domain.Entities.Contact
                {
                    Id = command.Id,
                    Name = command.Name,
                    Email = command.Email,
                    Phone = normalizedPhone,
                    LastContactedOn = command.LastContactedOn,
                },
                cancellationToken
            );
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Contact with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Contact {ContactId} updated by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
