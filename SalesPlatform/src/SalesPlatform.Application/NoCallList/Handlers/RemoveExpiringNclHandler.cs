using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.NoCallList.Handlers;

public class RemoveExpiringNclHandler(
    ILogger<RemoveExpiringNclHandler> logger,
    IRepository repository,
    ICache cache
) : ICommandHandler<RemoveExpiringNclCommand>
{
    public async Task Handle(RemoveExpiringNclCommand _, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Removing expired No-Call-List entries as of {Date}",
            DateTime.UtcNow
        );

        await repository.NoCallList.RemoveExpiringToday(cancellationToken);
        await cache.RemoveByPrefixAsync(CacheKeys.NoCallList, cancellationToken);
    }
}
