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

            FollowUpGuards.EnsureCanViewOrUpdate(_currentUser, followUp);

            followUp.DueAt = command.DueAt;
            followUp.Notes = command.Notes;

            await _repo.Update(followUp);
        }
    }
}
