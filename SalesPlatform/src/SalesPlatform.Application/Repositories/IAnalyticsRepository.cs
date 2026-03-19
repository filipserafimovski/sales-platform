using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Repositories;

public interface IAnalyticsRepository
{
    Task<IReadOnlyList<HighestGrossingProduct>> GetHighestGrossingProducts(
        int limit,
        DateTime startDate,
        DateTime endDate
    );

    Task<IReadOnlyList<RevenueBySalesRep>> GetRevenueBySalesRep(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    );

    Task<IReadOnlyList<RevenueBySalesManager>> GetRevenueBySalesManager(
        DateTime startDate,
        DateTime endDate,
        long? salesManagerId = null
    );

    Task<IReadOnlyList<RevenueByCompany>> GetRevenueByCompany(DateTime startDate, DateTime endDate);

    Task<IReadOnlyList<RevenueByIndustry>> GetRevenueByIndustry(
        DateTime startDate,
        DateTime endDate
    );

    Task<IReadOnlyList<DailyLoggedLeads>> GetDailyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    );

    Task<IReadOnlyList<MonthlyLoggedLeads>> GetMonthlyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    );

    Task<decimal?> GetAverageFollowUpsUntilDecision();

    Task InsertMonthlySummary(int year, int month, string payload);

    Task<string?> GetMonthlySummaryPayload(int year, int month);

    Task<IReadOnlyList<ActivityRow>> GetActivityReport(
        long employeeId,
        DateTime startDate,
        DateTime endDate
    );

    Task UpsertQuarterlyLeaderboard(DateTime start, DateTime end);

    Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardRows(DateTime start);
}
