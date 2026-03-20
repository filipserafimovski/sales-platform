using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class RemoveNoCallListEntryHandler(
        ILogger<RemoveNoCallListEntryHandler> logger,
        INoCallListRepository repo,
        ICurrentUser currentUser
    ) : ICommandHandler<RemoveNoCallListEntryCommand>
    {
        public async Task Handle(
            RemoveNoCallListEntryCommand command,
            CancellationToken cancellationToken
        )
        {
            NoCallListGuards.EnsureCanRemove(currentUser);

            logger.LogInformation(
                "Employee {EmployeeId} is removing Entry {EntryId} from No-Call-List",
                currentUser.EmployeeId,
                command.EntryId
            );

            await repo.RemoveEntry(command.EntryId, cancellationToken);
        }
    }
}
