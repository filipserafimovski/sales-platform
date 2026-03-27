using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GetMonthlySummaryQuery(int Year, int Month) : IQuery<MonthlySummary>;
