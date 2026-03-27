using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Abstractions.Repositories;

public interface IAnalyticsRepository
{
    Task<IReadOnlyList<HighestGrossingProduct>> GetHighestGrossingProducts(
        int limit,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<RevenueBySalesRep>> GetRevenueBySalesRep(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesRepId = null
    );

    Task<IReadOnlyList<RevenueBySalesManager>> GetRevenueBySalesManager(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesManagerId = null
    );

    Task<IReadOnlyList<RevenueByCompany>> GetRevenueByCompany(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<RevenueByIndustry>> GetRevenueByIndustry(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<DailyLoggedLeads>> GetDailyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesRepId = null
    );

    Task<IReadOnlyList<MonthlyLoggedLeads>> GetMonthlyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesRepId = null
    );

    Task<decimal?> GetAverageFollowUpsUntilDecision(CancellationToken cancellationToken);

    Task InsertMonthlySummary(
        int year,
        int month,
        string payload,
        CancellationToken cancellationToken
    );

    Task<string?> GetMonthlySummaryPayload(
        int year,
        int month,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<ActivityRow>> GetActivityReport(
        long employeeId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    );

    Task UpsertQuarterlyLeaderboard(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardRows(
        DateTime start,
        CancellationToken cancellationToken
    );
}
