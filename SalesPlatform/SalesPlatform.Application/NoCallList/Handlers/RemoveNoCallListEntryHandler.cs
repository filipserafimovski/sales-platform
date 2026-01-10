using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class RemoveNoCallListEntryHandler(INoCallListRepository repo, ICurrentUser currentUser)
    {
        private readonly INoCallListRepository _repo = repo;
        private readonly ICurrentUser _currentUser = currentUser;

        public async Task Handle(RemoveNoCallListEntryCommand command)
        {
            NoCallListGuards.EnsureCanRemove(_currentUser);
            await _repo.RemoveEntry(command.EntryId);
        }
    }
}
