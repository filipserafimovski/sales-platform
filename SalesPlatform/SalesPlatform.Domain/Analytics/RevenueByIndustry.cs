using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Analytics;

public record RevenueByIndustry(
    CompanyIndustry Industry,
    decimal Revenue
);