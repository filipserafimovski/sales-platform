using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetHighestGrossingProductsQuery(
    int Limit,
    DateTime StartDate,
    DateTime EndDate
) : IQuery<IReadOnlyList<HighestGrossingProductDto>>;