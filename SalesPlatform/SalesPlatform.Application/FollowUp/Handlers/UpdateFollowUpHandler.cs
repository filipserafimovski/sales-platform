using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class UpdateFollowUpHandler(IFollowUpRepository repo)
    {
        private readonly IFollowUpRepository _repo = repo;

        public async Task Handle(UpdateFollowUpCommand command)
        {
            var followUp = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("FollowUp not found");

            followUp.DueAt = command.DueAt;
            followUp.Notes = command.Notes;

            await _repo.Update(followUp);
        }
    }
}
