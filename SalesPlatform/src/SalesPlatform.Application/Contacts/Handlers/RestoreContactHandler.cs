using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Contacts.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class RestoreContactHandler(
        ILogger<RestoreContactHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<RestoreContactCommand>
    {
        public async Task Handle(RestoreContactCommand command, CancellationToken cancellationToken)
        {
            ContactGuards.EnsureCanDelete(currentUser);

            var contact =
                await repository.Contacts.GetById(command.Id, cancellationToken, deletedOnly: true)
                ?? throw new NotFoundException($"Deleted contact with Id = {command.Id} not found");

            var company = await repository.Companies.GetById(contact.CompanyId, cancellationToken);
            if (company is null)
            {
                throw new BusinessRuleException(
                    "Contact cannot be restored while its company is marked for deletion."
                );
            }

            var affectedRows = await repository.Contacts.Restore(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Deleted contact with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Contact {ContactId} restored by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
