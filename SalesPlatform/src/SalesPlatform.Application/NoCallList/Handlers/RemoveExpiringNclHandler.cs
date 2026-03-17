using System.Globalization;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.NoCallList.Handlers;

public class RemoveExpiringNclHandler(
    ILogger<RemoveExpiringNclHandler> logger,
    INoCallListRepository repo
) : ICommandHandler<RemoveExpiringNclCommand>
{
    public Task Handle(RemoveExpiringNclCommand command)
    {
        logger.LogInformation(
            "Removing No-Call-List entries expiring today - {Date}",
            DateTime.UtcNow.Date.ToString(CultureInfo.InvariantCulture)
        );

        return repo.RemoveExpiringToday();
    }
}
