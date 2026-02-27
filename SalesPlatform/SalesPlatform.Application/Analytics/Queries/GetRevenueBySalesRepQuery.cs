namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueBySalesRepQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesRepId = null
);