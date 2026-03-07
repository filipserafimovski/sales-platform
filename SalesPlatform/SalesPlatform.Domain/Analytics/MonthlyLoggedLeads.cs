namespace SalesPlatform.Domain.Analytics;

public record MonthlyLoggedLeads(
    int Year,
    int Month,
    int Count
);