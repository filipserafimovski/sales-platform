using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.FollowUps.Handlers
{
    public class MarkFollowUpCompletedHandler(
        ILogger<MarkFollowUpCompletedHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository
    ) : ICommandHandler<MarkFollowUpCompletedCommand>
    {
        public async Task Handle(
            MarkFollowUpCompletedCommand command,
            CancellationToken cancellationToken
        )
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var followUp =
                    await repository.FollowUps.GetById(command.Id, cancellationToken)
                    ?? throw new NotFoundException($"FollowUp with Id = {command.Id} not found");

                if (followUp.CompletedAt.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Follow-up {command.Id} already completed"
                    );
                }

                var lead =
                    await repository.Leads.GetById(followUp.LeadId, cancellationToken)
                    ?? throw new NotFoundException($"Lead with Id = {followUp.LeadId} not found");

                if (lead.Status is LeadStatus.Won or LeadStatus.Lost)
                {
                    throw new InvalidOperationException("Lead already closed");
                }

                FollowUpGuards.EnsureCanComplete(currentUser, followUp);

                await repository.FollowUps.MarkCompleted(
                    command.Id,
                    command.CompletedAt,
                    cancellationToken
                );

                // Update lead status based on followUp result
                var newStatus = GetStatusFromCompletionResult(command.Result);

                if (newStatus == LeadStatus.Qualified)
                {
                    if (
                        !command.NewFollowUpDueAt.HasValue
                        || string.IsNullOrWhiteSpace(command.NewFollowUpNotes)
                    )
                    {
                        throw new BusinessRuleException("Qualified lead requires a new follow-up");
                    }

                    await EnsureAssigneeIsAllowed(
                        lead.SalesRepId,
                        currentUser.EmployeeId,
                        cancellationToken
                    );

                    var newFollowUp = new FollowUp
                    {
                        LeadId = followUp.LeadId,
                        AssignedTo = currentUser.EmployeeId,
                        DueAt = command.NewFollowUpDueAt.Value,
                        Notes = command.NewFollowUpNotes,
                        CreatedAt = command.CompletedAt,
                    };

                    await repository.FollowUps.Create(newFollowUp, cancellationToken);
                }

                await repository.Leads.UpdateStatus(followUp.LeadId, newStatus, cancellationToken);

                await repository.Contacts.UpdateLastContactedOn(
                    lead.ContactId,
                    command.CompletedAt,
                    cancellationToken
                );

                await repository.NoCallList.UpdateExpiresAt(
                    lead.ContactId,
                    command.CompletedAt.AddDays(LeadConstants.ContactCooldownDays),
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "Follow-up {FollowUpId} successfully completed by {EmployeeId}",
                    command.Id,
                    currentUser.EmployeeId
                );
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "FollowUp {FollowUpId} unsuccessfully completed by {EmployeeId}",
                    command.Id,
                    currentUser.EmployeeId
                );

                await unitOfWork.RollbackAsync();
                throw;
            }
        }

        private static LeadStatus GetStatusFromCompletionResult(FollowUpCompletionResult result)
        {
            return result switch
            {
                FollowUpCompletionResult.NotReady => LeadStatus.Qualified,
                FollowUpCompletionResult.Bought => LeadStatus.Won,
                FollowUpCompletionResult.Declined => LeadStatus.Lost,
                _ => throw new NotImplementedException(),
            };
        }

        private async Task EnsureAssigneeIsAllowed(
            long leadSalesRepId,
            long assignedTo,
            CancellationToken cancellationToken
        )
        {
            var assignee =
                await repository.Employees.GetById(assignedTo, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {assignedTo} not found");

            if (assignee.Role != EmployeeRole.SalesRep)
            {
                throw new BusinessRuleException("Follow-ups can only be assigned to sales reps.");
            }

            var leadOwner =
                await repository.Employees.GetById(leadSalesRepId, cancellationToken)
                ?? throw new NotFoundException($"SalesRep with Id = {leadSalesRepId} not found");

            var isLeadOwner = assignee.Id == leadOwner.Id;
            var isTeammate =
                leadOwner.ManagerId.HasValue
                && assignee.ManagerId.HasValue
                && leadOwner.ManagerId.Value == assignee.ManagerId.Value;

            if (!isLeadOwner && !isTeammate)
            {
                throw new BusinessRuleException(
                    "Follow-up assignee must be the lead owner or a teammate."
                );
            }
        }
    }
}
