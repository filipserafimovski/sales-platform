using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Lead.Commands;

namespace SalesPlatform.Application.Lead.Handlers
{
    public class DeleteLeadHandler(ICurrentUser currentUser, ILeadRepository repo)
        : ICommandHandler<DeleteLeadCommand>
    {
        public async Task Handle(DeleteLeadCommand command)
        {
            LeadGuards.EnsureCanDelete(currentUser);
            
            var affectedRows = await repo.Delete(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Lead with Id = {command.Id} not found");
            }
        }
    }
}
