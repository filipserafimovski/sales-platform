using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class UpdateFollowUpHandler(
        ILogger<UpdateFollowUpHandler> logger,
        ICurrentUser currentUser,
        IFollowUpRepository repo
    ) : ICommandHandler<UpdateFollowUpCommand>
    {
        public async Task Handle(UpdateFollowUpCommand command, CancellationToken cancellationToken)
        {
            var followUp =
                await repo.GetById(command.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {command.Id} not found");

            FollowUpGuards.EnsureCanUpdate(currentUser, followUp);

            if (followUp.CompletedAt.HasValue)
            {
                throw new InvalidOperationException(
                    $"Cannot modify a completed follow-up, Id = {command.Id}."
                );
            }

            followUp.DueAt = command.DueAt;

            if (!string.IsNullOrWhiteSpace(command.Notes))
            {
                followUp.Notes = string.IsNullOrWhiteSpace(followUp.Notes)
                    ? command.Notes
                    : $"{followUp.Notes}\n{command.Notes}";
            }

            await repo.Update(followUp, cancellationToken);

            logger.LogInformation(
                "FollowUp {FollowUpId} updated by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
