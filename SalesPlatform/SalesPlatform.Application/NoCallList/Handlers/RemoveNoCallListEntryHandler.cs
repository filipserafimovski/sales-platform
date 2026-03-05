using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class RemoveNoCallListEntryHandler(INoCallListRepository repo, ICurrentUser currentUser)
        : ICommandHandler<RemoveNoCallListEntryCommand>
    {
        public async Task Handle(RemoveNoCallListEntryCommand command)
        {
            NoCallListGuards.EnsureCanRemove(currentUser);
            await repo.RemoveEntry(command.EntryId);
        }
    }
}
