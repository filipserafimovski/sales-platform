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
        IUnitOfWork unitOfWork,
        IFollowUpRepository followUpRepo,
        ILeadRepository leadRepo,
        IContactRepository contactRepo,
        INoCallListRepository nclRepo
    ) : ICommandHandler<MarkFollowUpCompletedCommand>
    {
        public async Task Handle(MarkFollowUpCompletedCommand command)
        {
            await unitOfWork.BeginTransactionAsync();
            try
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
                        CreatedAt = command.CompletedAt
                    };

                    await followUpRepo.Create(newFollowUp);
                }

                await leadRepo.UpdateStatus(
                    followUp.LeadId,
                    newStatus
                );

                await contactRepo.UpdateLastContactedOn(
                    lead.ContactId,
                    command.CompletedAt
                );

                await nclRepo.UpdateExpiresAt(
                    lead.ContactId,
                    command.CompletedAt.AddDays(30)
                );

                await unitOfWork.CommitAsync();
            }
            catch
            {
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
                _ => throw new NotImplementedException()
            };
        }
    }
}
