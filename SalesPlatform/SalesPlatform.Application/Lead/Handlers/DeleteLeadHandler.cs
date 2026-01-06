using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Lead.Commands;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class DeleteLeadHandler(ILeadRepository repo)
    {
        private readonly ILeadRepository _repo = repo;

        public async Task Handle(DeleteLeadCommand command)
        {
            var lead = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Lead not found");
            await _repo.Delete(lead.Id);
        }
    }
}
