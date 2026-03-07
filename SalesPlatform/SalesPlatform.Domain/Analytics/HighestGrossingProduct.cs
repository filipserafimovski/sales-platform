namespace SalesPlatform.Domain.Analytics;

public record HighestGrossingProduct(
    long ProductId,
    string ProductName,
    decimal Revenue
);