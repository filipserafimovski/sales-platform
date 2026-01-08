using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class DeleteFollowUpHandler(ICurrentUser currentUser, IFollowUpRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IFollowUpRepository _repo = repo;

        public async Task Handle(DeleteFollowUpCommand command)
        {
            FollowUpGuards.EnsureCanCreate(_currentUser);

            var followUp = await _repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"FollowUp with Id={command.Id} not found.");

            await _repo.Delete(followUp.Id);
        }
    }
}
