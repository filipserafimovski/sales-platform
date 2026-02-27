namespace SalesPlatform.Application.Analytics.Queries;

public record GetDailyLoggedLeadsQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesRepId = null
);