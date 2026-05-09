using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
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
        long? salesRepId = null,
        long? managerId = null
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
        long? salesRepId = null,
        long? managerId = null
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

    Task RebuildQuarterlyLeaderboard(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardRows(
        DateTime start,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<QuarterlyLeaderboardEntry>> GetQuarterlyLeaderboard(
        DateTime periodStart,
        int limit,
        CancellationToken cancellationToken
    );

    Task CreateActivityReportEntry(
        string reportId,
        long employeeId,
        long requestedBy,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    );

    Task MarkActivityReportProcessing(string reportId, CancellationToken cancellationToken);

    Task MarkActivityReportCompleted(
        string reportId,
        string filePath,
        string fileName,
        CancellationToken cancellationToken
    );

    Task MarkActivityReportFailed(
        string reportId,
        string errorMessage,
        CancellationToken cancellationToken
    );

    Task<ActivityReportRecord?> GetActivityReportById(
        string reportId,
        CancellationToken cancellationToken
    );

    Task<PagedResult<ActivityReportRecord>> GetActivityReportsRequestedBy(
        long requestedBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sortBy = null,
        SortDirection sortDirection = SortDirection.Desc
    );

    Task<int> CountActiveActivityReports(long requestedBy, CancellationToken cancellationToken);

    Task<IReadOnlyList<ActivityReportRecord>> GetCompletedActivityReportsBefore(
        DateTime cutoff,
        CancellationToken cancellationToken
    );

    Task<int> HardDeleteActivityReports(
        IEnumerable<string> reportIds,
        CancellationToken cancellationToken
    );
}
