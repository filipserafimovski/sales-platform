namespace SalesPlatform.Domain.Analytics;

public record RevenueBySalesManager(
    long SalesManagerId,
    decimal Revenue,
    string? SalesManagerName = null
);
