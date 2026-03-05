using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueBySalesManagerQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesManagerId = null
) : IQuery<IReadOnlyList<RevenueBySalesManagerDto>>;