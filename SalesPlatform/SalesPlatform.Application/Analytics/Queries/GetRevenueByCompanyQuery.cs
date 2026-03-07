using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueByCompanyQuery(
    DateTime StartDate,
    DateTime EndDate
) : IQuery<IReadOnlyList<RevenueByCompany>>;