using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class DeleteFollowUpHandler(IFollowUpRepository repo)
    {
        private readonly IFollowUpRepository _repo = repo;

        public async Task Handle(DeleteFollowUpCommand command)
        {
            var followUp = await _repo.GetById(command.Id);
            if (followUp == null)
                throw new InvalidOperationException("FollowUp not found");

            await _repo.Delete(command.Id);
        }
    }
}
