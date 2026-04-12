using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class UpdateFollowUpHandler(
        ILogger<UpdateFollowUpHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<UpdateFollowUpCommand>
    {
        public async Task Handle(UpdateFollowUpCommand command, CancellationToken cancellationToken)
        {
            var followUp =
                await repository.FollowUps.GetById(command.Id, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {command.Id} not found");

            if (
                currentUser.Role != EmployeeRole.SalesManager
                || !await repository.Employees.IsManagedBy(
                    followUp.AssignedTo,
                    currentUser.EmployeeId,
                    cancellationToken
                )
            )
            {
                FollowUpGuards.EnsureCanUpdate(currentUser, followUp);
            }

            if (followUp.CompletedAt.HasValue)
            {
                throw new BusinessRuleException(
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

            await repository.FollowUps.Update(followUp, cancellationToken);

            logger.LogInformation(
                "FollowUp {FollowUpId} updated by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
