using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Leads.Handlers
{
    public class RestoreLeadHandler(
        ILogger<RestoreLeadHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<RestoreLeadCommand>
    {
        public async Task Handle(RestoreLeadCommand command, CancellationToken cancellationToken)
        {
            LeadGuards.EnsureCanDelete(currentUser);

            var lead =
                await repository.Leads.GetById(command.Id, cancellationToken, deletedOnly: true)
                ?? throw new NotFoundException($"Deleted lead with Id = {command.Id} not found");

            var contact = await repository.Contacts.GetById(lead.ContactId, cancellationToken);
            if (contact is null)
            {
                throw new BusinessRuleException(
                    "Lead cannot be restored while its contact is marked for deletion."
                );
            }

            var affectedRows = await repository.Leads.Restore(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Deleted lead with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Lead {LeadId} restored by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
