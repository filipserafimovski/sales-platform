using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class DeleteFollowUpHandler(ICurrentUser currentUser, IFollowUpRepository repo)
        : ICommandHandler<DeleteFollowUpCommand>
    {
        public async Task Handle(DeleteFollowUpCommand command)
        {
            FollowUpGuards.EnsureCanCreate(currentUser);

            var followUp = await repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"FollowUp with Id = {command.Id} not found.");

            await repo.Delete(followUp.Id);
        }
    }
}
