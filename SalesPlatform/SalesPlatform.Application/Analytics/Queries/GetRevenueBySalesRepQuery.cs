using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueBySalesRepQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesRepId = null
) : IQuery<IReadOnlyList<RevenueBySalesRepDto>>;