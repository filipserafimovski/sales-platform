using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class SoftDeleteFollowUpHandler(
        ILogger<SoftDeleteFollowUpHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<SoftDeleteFollowUpCommand>
    {
        public async Task Handle(
            SoftDeleteFollowUpCommand command,
            CancellationToken cancellationToken
        )
        {
            var followUp =
                await repository.FollowUps.GetById(command.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {command.Id} not found");

            var lead =
                await repository.Leads.GetById(followUp.LeadId, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {followUp.LeadId} not found");

            FollowUpGuards.EnsureCanDelete(currentUser, followUp, lead);

            var affectedRows = await repository.FollowUps.SoftDelete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"FollowUp with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "{EmployeeId} deleted a follow-up {FollowUpId}",
                currentUser.EmployeeId,
                command.Id
            );
        }
    }
}
