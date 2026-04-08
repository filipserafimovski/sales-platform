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
            "Removing No-Call-List entries expiring today - {Date}",
            DateTime.UtcNow.Date
        );

        await repository.NoCallList.RemoveExpiringToday(cancellationToken);
        await cache.RemoveAsync(CacheKeys.NoCallList, cancellationToken);
    }
}
