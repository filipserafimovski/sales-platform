using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class DeleteLeadHandler(ICurrentUser currentUser, ILeadRepository repo)
        : ICommandHandler<DeleteLeadCommand>
    {
        public async Task Handle(DeleteLeadCommand command)
        {
            LeadGuards.EnsureCanDelete(currentUser);

            var lead = await repo.GetById(command.Id)
                       ?? throw new InvalidOperationException($"Lead with Id = {command.Id} not found");
            
            await repo.Delete(lead.Id);
        }
    }
}
