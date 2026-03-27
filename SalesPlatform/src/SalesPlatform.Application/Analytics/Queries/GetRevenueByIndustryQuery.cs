using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueByIndustryQuery(DateTime StartDate, DateTime EndDate)
    : IQuery<IReadOnlyList<RevenueByIndustry>>;
