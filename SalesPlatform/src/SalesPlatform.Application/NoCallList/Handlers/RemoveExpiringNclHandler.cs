using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.NoCallList.Handlers;

public class RemoveExpiringNclHandler(
    ILogger<RemoveExpiringNclHandler> logger,
    IRepository repository
) : ICommandHandler<RemoveExpiringNclCommand>
{
    public Task Handle(RemoveExpiringNclCommand _, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Removing No-Call-List entries expiring today - {Date}",
            DateTime.UtcNow.Date
        );

        return repository.NoCallList.RemoveExpiringToday(cancellationToken);
    }
}
