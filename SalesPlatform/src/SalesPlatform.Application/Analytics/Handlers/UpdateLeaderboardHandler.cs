using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class UpdateLeaderboardHandler(
    ILogger<UpdateLeaderboardHandler> logger,
    IAnalyticsRepository repo
) : ICommandHandler<UpdateLeaderboardCommand>
{
    public async Task Handle(UpdateLeaderboardCommand _, CancellationToken cancellationToken)
    {
        var (start, end) = DateHelpers.GetCurrentQuarter();

        await repo.UpsertQuarterlyLeaderboard(start, end, cancellationToken);

        logger.LogInformation(
            "Quarterly leaderboard updated successfully for period {Start} - {End}",
            start,
            end
        );
    }
}
