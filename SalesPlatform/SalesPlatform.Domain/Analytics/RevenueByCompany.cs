namespace SalesPlatform.Domain.Analytics;

public record RevenueByCompany(
    long CompanyId,
    string CompanyName,
    decimal Revenue
);