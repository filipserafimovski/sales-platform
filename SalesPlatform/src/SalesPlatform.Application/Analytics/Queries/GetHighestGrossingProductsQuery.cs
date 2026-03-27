using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetHighestGrossingProductsQuery(int Limit, DateTime StartDate, DateTime EndDate)
    : IQuery<IReadOnlyList<HighestGrossingProduct>>;
