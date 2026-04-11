using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetQuarterlyLeaderboardHandler(
    ILogger<GetQuarterlyLeaderboardHandler> logger,
    IRepository repository
) : IQueryHandler<GetQuarterlyLeaderboardQuery, IReadOnlyList<QuarterlyLeaderboardEntry>>
{
    public async Task<IReadOnlyList<QuarterlyLeaderboardEntry>> Handle(
        GetQuarterlyLeaderboardQuery query,
        CancellationToken cancellationToken
    )
    {
        var (start, _) = DateTimeHelpers.GetQuarterRange(query.StartDate ?? DateTime.UtcNow);

        logger.LogInformation(
            "Fetching quarterly leaderboard for period starting {PeriodStart}",
            start
        );

        return await repository.Analytics.GetQuarterlyLeaderboard(
            start,
            query.Limit,
            cancellationToken
        );
    }
}
