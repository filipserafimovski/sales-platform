namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueBySalesManagerQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesManagerId = null
);