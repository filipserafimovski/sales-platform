using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueBySalesManagerQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesManagerId = null
) : IQuery<IReadOnlyList<RevenueBySalesManager>>;
