namespace SalesPlatform.Application.Analytics.DTOs;

public record RevenueByCompanyDto(
    long CompanyId,
    string CompanyName,
    decimal Revenue
);