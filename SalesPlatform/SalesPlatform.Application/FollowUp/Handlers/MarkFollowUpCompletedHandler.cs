using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class MarkFollowUpCompletedHandler(IFollowUpRepository repo)
    {
        private readonly IFollowUpRepository _repo = repo;

        public Task Handle(MarkFollowUpCompletedCommand command)
        {
            return _repo.MarkCompleted(command.Id, command.CompletedAt);
        }
    }
}
