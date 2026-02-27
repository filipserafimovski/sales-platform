using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Analytics.DTOs;

public record RevenueByIndustryDto(
    CompanyIndustry Industry,
    decimal Revenue
);