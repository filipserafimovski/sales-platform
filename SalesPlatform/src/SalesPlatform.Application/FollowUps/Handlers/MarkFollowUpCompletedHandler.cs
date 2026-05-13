using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUps.Commands;
using SalesPlatform.Application.FollowUps.DTOs;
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
    ) : ICommandHandler<MarkFollowUpCompletedCommand, FollowUpCompletionDto>
    {
        public async Task<FollowUpCompletionDto> Handle(
            MarkFollowUpCompletedCommand command,
            CancellationToken cancellationToken
        )
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var followUp = await GetActiveFollowUp(command.Id, cancellationToken);
                var lead = await GetOpenLead(followUp.LeadId, cancellationToken);
                var newStatus = GetStatusFromCompletionResult(command.Result);

                FollowUpGuards.EnsureCanComplete(currentUser, followUp);

                await repository.FollowUps.MarkCompleted(
                    command.Id,
                    command.CompletedAt,
                    cancellationToken
                );

                await CreateNextFollowUpIfRequired(
                    command,
                    followUp,
                    lead,
                    newStatus,
                    cancellationToken
                );

                await repository.Leads.UpdateStatus(followUp.LeadId, newStatus, cancellationToken);

                var orderId = await CreateOrderIfLeadWasWon(
                    lead,
                    newStatus,
                    command.CompletedAt,
                    cancellationToken
                );

                await UpdateContactCooldown(lead.ContactId, command.CompletedAt, cancellationToken);

                await unitOfWork.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "Follow-up {FollowUpId} successfully completed by {EmployeeId}",
                    command.Id,
                    currentUser.EmployeeId
                );

                return new FollowUpCompletionDto(
                    command.Id,
                    followUp.LeadId,
                    command.Result,
                    newStatus,
                    orderId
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

        private async Task<FollowUp> GetActiveFollowUp(
            long followUpId,
            CancellationToken cancellationToken
        )
        {
            var followUp =
                await repository.FollowUps.GetById(followUpId, cancellationToken)
                ?? throw new NotFoundException($"FollowUp with Id = {followUpId} not found");

            if (followUp.CompletedAt.HasValue)
            {
                throw new InvalidOperationException($"Follow-up {followUpId} already completed");
            }

            return followUp;
        }

        private async Task<Lead> GetOpenLead(long leadId, CancellationToken cancellationToken)
        {
            var lead =
                await repository.Leads.GetById(leadId, cancellationToken)
                ?? throw new NotFoundException($"Lead with Id = {leadId} not found");

            if (lead.Status is LeadStatus.Won or LeadStatus.Lost)
            {
                throw new InvalidOperationException("Lead already closed");
            }

            return lead;
        }

        private async Task CreateNextFollowUpIfRequired(
            MarkFollowUpCompletedCommand command,
            FollowUp followUp,
            Lead lead,
            LeadStatus newStatus,
            CancellationToken cancellationToken
        )
        {
            if (newStatus != LeadStatus.Qualified)
            {
                return;
            }

            if (!command.NewFollowUpDueAt.HasValue)
            {
                throw new BusinessRuleException("Qualified lead requires a new follow-up");
            }

            if (string.IsNullOrWhiteSpace(command.NewFollowUpNotes))
            {
                throw new BusinessRuleException("New follow-up requires notes from the previous.");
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

        private async Task<long?> CreateOrderIfLeadWasWon(
            Lead lead,
            LeadStatus newStatus,
            DateTime completedAt,
            CancellationToken cancellationToken
        )
        {
            if (newStatus != LeadStatus.Won)
            {
                return null;
            }

            if (await repository.Orders.ExistsForLead(lead.Id, cancellationToken))
            {
                var existingOrders = await repository.Orders.GetByLeadId(
                    lead.Id,
                    1,
                    1,
                    cancellationToken
                );
                return existingOrders.Items.FirstOrDefault()?.Id;
            }

            var salesRep =
                await repository.Employees.GetById(lead.SalesRepId, cancellationToken)
                ?? throw new NotFoundException($"SalesRep with Id = {lead.SalesRepId} not found");

            return await repository.Orders.Create(
                new Order
                {
                    LeadId = lead.Id,
                    SalesRepId = lead.SalesRepId,
                    OverseenByManagerId = salesRep.ManagerId,
                    TotalAmount = 0,
                    CreatedAt = completedAt,
                },
                cancellationToken
            );
        }

        private async Task UpdateContactCooldown(
            long contactId,
            DateTime completedAt,
            CancellationToken cancellationToken
        )
        {
            await repository.Contacts.UpdateLastContactedOn(
                contactId,
                completedAt,
                cancellationToken
            );

            await repository.NoCallList.UpdateExpiresAt(
                contactId,
                completedAt.AddDays(LeadConstants.ContactCooldownDays),
                cancellationToken
            );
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
