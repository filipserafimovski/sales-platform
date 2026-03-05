using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.FollowUp.Commands;

namespace SalesPlatform.Application.FollowUp.Handlers
{
    public class DeleteFollowUpHandler(ICurrentUser currentUser, IFollowUpRepository repo)
        : ICommandHandler<DeleteFollowUpCommand>
    {
        public async Task Handle(DeleteFollowUpCommand command)
        {
            FollowUpGuards.EnsureCanCreate(currentUser);

            var affectedRows = await repo.Delete(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"FollowUp with Id = {command.Id} not found");
            }
        }
    }
}
