using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.NoCallList.Handlers
{
    public class HardDeleteNoCallListEntryHandler(
        ILogger<HardDeleteNoCallListEntryHandler> logger,
        IRepository repository,
        ICurrentUser currentUser,
        ICache cache
    ) : ICommandHandler<HardDeleteNoCallListEntryCommand>
    {
        public async Task Handle(
            HardDeleteNoCallListEntryCommand command,
            CancellationToken cancellationToken
        )
        {
            NoCallListGuards.EnsureCanRemove(currentUser);

            logger.LogInformation(
                "Employee {EmployeeId} is removing Entry {EntryId} from No-Call-List",
                currentUser.EmployeeId,
                command.EntryId
            );

            await repository.NoCallList.HardDeleteEntry(command.EntryId, cancellationToken);
            await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);
        }
    }
}
