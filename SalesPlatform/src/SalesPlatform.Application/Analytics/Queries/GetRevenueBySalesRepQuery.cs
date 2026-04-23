using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueBySalesRepQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesRepId = null,
    long? ManagerId = null
) : IQuery<IReadOnlyList<RevenueBySalesRep>>;
