using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueByCompanyQuery(
    DateTime StartDate,
    DateTime EndDate
) : IQuery<IReadOnlyList<RevenueByCompanyDto>>;