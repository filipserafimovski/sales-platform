using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueByIndustryQuery(
    DateTime StartDate,
    DateTime EndDate
) : IQuery<IReadOnlyList<RevenueByIndustryDto>>;