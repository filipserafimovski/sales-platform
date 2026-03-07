namespace SalesPlatform.Domain.Analytics;

public record RevenueBySalesRep(
    long SalesRepId,
    decimal Revenue
);