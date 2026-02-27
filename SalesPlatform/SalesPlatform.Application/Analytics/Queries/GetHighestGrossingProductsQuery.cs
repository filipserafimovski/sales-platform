namespace SalesPlatform.Application.Analytics.Queries;

public record GetHighestGrossingProductsQuery(
    int Limit,
    DateTime StartDate,
    DateTime EndDate
);