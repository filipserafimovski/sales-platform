namespace SalesPlatform.Application.Analytics.Queries;

public record GetMonthlyLoggedLeadsQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesRepId = null
);