using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Commands;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class UpdateLeadStatusHandler(ILeadRepository repo)
    {
        private readonly ILeadRepository _repo = repo;

        public Task Handle(UpdateLeadStatusCommand command)
        {
            return _repo.UpdateStatus(command.Id, command.Status);
        }
    }
}
