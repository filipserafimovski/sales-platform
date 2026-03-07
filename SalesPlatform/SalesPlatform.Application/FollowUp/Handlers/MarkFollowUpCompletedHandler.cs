using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class MarkFollowUpCompletedHandler(
        ICurrentUser currentUser, 
        IFollowUpRepository followUpRepo,
        ILeadRepository leadRepo
    ) : ICommandHandler<MarkFollowUpCompletedCommand>
    {
        public async Task Handle(MarkFollowUpCompletedCommand command)
        {
            var followUp = await followUpRepo.GetById(command.Id)
                ?? throw new NotFoundException($"FollowUp with Id = {command.Id} not found");
            
            var lead = await leadRepo.GetById(followUp.LeadId)
                ?? throw new NotFoundException($"Lead with Id = {followUp.LeadId} not found");

            if (lead.Status is LeadStatus.Won or LeadStatus.Lost)
            {
                throw new InvalidOperationException("Lead already closed");
            }

            FollowUpGuards.EnsureCanComplete(currentUser, followUp);

            await followUpRepo.MarkCompleted(command.Id, command.CompletedAt);
            
            // Update lead status based on followUp result
            var newStatus = GetStatusFromCompletionResult(command.Result);

            if (newStatus == LeadStatus.Qualified)
            {
                if (
                    !command.NewFollowUpDueAt.HasValue || 
                    string.IsNullOrWhiteSpace(command.NewFollowUpNotes)
                )
                {
                    throw new InvalidOperationException(
                        "Qualified lead requires a new follow-up"
                    );
                }

                var newFollowUp = new Entities.FollowUp
                {
                    LeadId = followUp.LeadId,
                    AssignedTo = currentUser.EmployeeId,
                    DueAt = command.NewFollowUpDueAt.Value,
                    Notes = command.NewFollowUpNotes,
                    CreatedAt = DateTime.UtcNow
                };

                await followUpRepo.Create(newFollowUp);
            }

            await leadRepo.UpdateStatus(
                followUp.LeadId,
                newStatus
            );
        }

        private static LeadStatus GetStatusFromCompletionResult(FollowUpCompletionResult result)
        {
            return result switch
            {
                FollowUpCompletionResult.NotReady => LeadStatus.Qualified,
                FollowUpCompletionResult.Bought => LeadStatus.Won,
                FollowUpCompletionResult.Declined => LeadStatus.Lost,
                _ => throw new NotImplementedException()
            };
        }
    }
}
