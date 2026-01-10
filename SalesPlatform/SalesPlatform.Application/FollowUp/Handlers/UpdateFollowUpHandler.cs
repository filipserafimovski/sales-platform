using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class UpdateFollowUpHandler(ICurrentUser currentUser, IFollowUpRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _repo = repo;

        public async Task Handle(UpdateFollowUpCommand command)
        {
            var followUp = await _repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"FollowUp with Id={command.Id} not found");

            FollowUpGuards.EnsureCanUpdate(_currentUser, followUp);
            
            if (followUp.CompletedAt.HasValue)
            {
                throw new InvalidOperationException(
                    $"Cannot modify a completed follow-up, Id={command.Id}."
                );
            }

            followUp.DueAt = command.DueAt;
            followUp.Notes = string.IsNullOrWhiteSpace(followUp.Notes)
                ? command.Notes
                : followUp.Notes + "\n" + command.Notes;

            await _repo.Update(followUp);
        }
    }
}
