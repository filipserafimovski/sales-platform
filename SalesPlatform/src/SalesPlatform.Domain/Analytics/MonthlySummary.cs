namespace SalesPlatform.Domain.Analytics;

public sealed record MonthlySummary(
    int Year,
    int Month,
    IReadOnlyList<MonthlyLoggedLeads> MonthlyLoggedLeads,
    IReadOnlyList<DailyLoggedLeads> DailyLoggedLeads,
    IReadOnlyList<RevenueByCompany> RevenueByCompany,
    IReadOnlyList<RevenueByIndustry> RevenueByIndustry,
    IReadOnlyList<RevenueBySalesManager> RevenueBySalesManager,
    IReadOnlyList<RevenueBySalesRep> RevenueBySalesRep,
    IReadOnlyList<HighestGrossingProduct> TopProducts
);
