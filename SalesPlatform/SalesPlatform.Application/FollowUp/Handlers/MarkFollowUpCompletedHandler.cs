using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class MarkFollowUpCompletedHandler(ICurrentUser currentUser, IFollowUpRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _repo = repo;

        public async Task Handle(MarkFollowUpCompletedCommand command)
        {
            var followUp = await _repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"FollowUp with Id={command.Id} not found");

            FollowUpGuards.EnsureCanComplete(_currentUser, followUp);

            await _repo.MarkCompleted(command.Id, command.CompletedAt);
        }
    }
}
