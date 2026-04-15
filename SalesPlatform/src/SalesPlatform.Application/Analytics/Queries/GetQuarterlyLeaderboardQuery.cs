using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GetQuarterlyLeaderboardQuery(DateTime? StartDate = null, int Limit = 10)
    : IQuery<IReadOnlyList<QuarterlyLeaderboardEntry>>;
