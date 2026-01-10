using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class MarkFollowUpCompletedHandler(
        ICurrentUser currentUser, 
        IFollowUpRepository repo,
        ILeadRepository leadRepo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _repo = repo;
        private readonly ILeadRepository _leadRepo = leadRepo;

        public async Task Handle(MarkFollowUpCompletedCommand command)
        {
            var followUp = await _repo.GetById(command.Id)
                ?? throw new InvalidOperationException($"FollowUp with Id={command.Id} not found");

            FollowUpGuards.EnsureCanComplete(_currentUser, followUp);

            await _repo.MarkCompleted(command.Id, command.CompletedAt);
            
            // Update lead status based on follow up result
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
                    AssignedTo = _currentUser.EmployeeId,
                    DueAt = command.NewFollowUpDueAt.Value,
                    Notes = command.NewFollowUpNotes,
                    CreatedAt = DateTime.UtcNow
                };

                await _repo.Create(newFollowUp);
            }

            await _leadRepo.UpdateStatus(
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
