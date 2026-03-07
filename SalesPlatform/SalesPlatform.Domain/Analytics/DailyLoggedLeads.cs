namespace SalesPlatform.Domain.Analytics;

public record DailyLoggedLeads(
    DateTime Date,
    int Count
);