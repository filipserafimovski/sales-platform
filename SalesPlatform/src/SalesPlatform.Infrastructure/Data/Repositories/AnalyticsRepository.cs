using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public class AnalyticsRepository(IDbConnectionFactory dbConnectionFactory) : IAnalyticsRepository
{
    private static readonly IReadOnlyDictionary<string, string> ActivityReportSortColumns =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["CreatedAt"] = "ar.CreatedAt",
            ["CompletedAt"] = "ar.CompletedAt",
            ["Status"] = "ar.Status",
        };

    public async Task<IReadOnlyList<HighestGrossingProduct>> GetHighestGrossingProducts(
        int limit,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT
                p.Id AS ProductId,
                p.Name AS ProductName,
                SUM(oi.UnitPrice * oi.Quantity * (100 - oi.DiscountPercent) / 100) AS Revenue
            FROM operations_OrderItems oi
            JOIN operations_Orders o ON o.Id = oi.OrderId
            JOIN operations_Products p ON p.Id = oi.ProductId
            WHERE o.CreatedAt >= @startDate
              AND o.CreatedAt < @endDate
            GROUP BY p.Id, p.Name
            ORDER BY Revenue DESC
            LIMIT @limit;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);
        cmd.AddParameter("@limit", limit);

        var list = new List<HighestGrossingProduct>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new HighestGrossingProduct(
                    reader.GetInt64("ProductId"),
                    reader.GetString("ProductName"),
                    reader.GetDecimal("Revenue")
                )
            );
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueBySalesRep>> GetRevenueBySalesRep(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesRepId = null,
        long? managerId = null
    )
    {
        var sql = $"""
            SELECT
                o.SalesRepId,
                e.Name AS SalesRepName,
                SUM(o.TotalAmount) AS Revenue
            FROM operations_Orders o
            JOIN operations_Employees e ON e.Id = o.SalesRepId
            WHERE o.CreatedAt >= @startDate
              AND o.CreatedAt < @endDate 
            """;

        if (salesRepId.HasValue)
        {
            sql += " AND o.SalesRepId = @salesRepId ";
        }

        if (managerId.HasValue)
        {
            sql += " AND o.OverseenByManagerId = @managerId ";
        }

        sql += "GROUP BY o.SalesRepId, e.Name ORDER BY Revenue DESC;";

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesRepId.HasValue)
        {
            cmd.AddParameter("@salesRepId", salesRepId.Value);
        }

        if (managerId.HasValue)
        {
            cmd.AddParameter("@managerId", managerId.Value);
        }

        var list = new List<RevenueBySalesRep>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new RevenueBySalesRep(
                    reader.GetInt64("SalesRepId"),
                    reader.GetDecimal("Revenue"),
                    reader.GetString("SalesRepName")
                )
            );
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueBySalesManager>> GetRevenueBySalesManager(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesManagerId = null
    )
    {
        var sql = $"""
            SELECT
                o.OverseenByManagerId AS SalesManagerId,
                m.Name AS SalesManagerName,
                SUM(o.TotalAmount) AS Revenue
            FROM operations_Orders o
            LEFT JOIN operations_Employees m ON m.Id = o.OverseenByManagerId
            WHERE o.CreatedAt >= @startDate
              AND o.CreatedAt < @endDate
              AND o.OverseenByManagerId IS NOT NULL
            """;

        if (salesManagerId.HasValue)
        {
            sql += " AND o.OverseenByManagerId = @managerId ";
        }

        sql += " GROUP BY o.OverseenByManagerId, m.Name ORDER BY Revenue DESC;";

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesManagerId.HasValue)
        {
            cmd.AddParameter("@managerId", salesManagerId.Value);
        }

        var list = new List<RevenueBySalesManager>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new RevenueBySalesManager(
                    reader.GetInt64("SalesManagerId"),
                    reader.GetDecimal("Revenue"),
                    reader.GetNullableString("SalesManagerName")
                )
            );
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueByCompany>> GetRevenueByCompany(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    )
    {
        var sql = $"""
            SELECT
                c.Id AS CompanyId,
                c.Name AS CompanyName,
                SUM(o.TotalAmount) AS Revenue
            FROM operations_Orders o
            JOIN sales_Leads l ON l.Id = o.LeadId
            JOIN sales_Contacts ct ON ct.Id = l.ContactId
            JOIN operations_Companies c ON c.Id = ct.CompanyId
            WHERE o.CreatedAt >= @startDate
              AND o.CreatedAt < @endDate
            GROUP BY c.Id, c.Name
            ORDER BY Revenue DESC;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        var list = new List<RevenueByCompany>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new RevenueByCompany(
                    reader.GetInt64("CompanyId"),
                    reader.GetString("CompanyName"),
                    reader.GetDecimal("Revenue")
                )
            );
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueByIndustry>> GetRevenueByIndustry(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    )
    {
        var sql = $"""
            SELECT
                CASE
                    WHEN c.Industry = 4 AND c.CustomIndustryName IS NOT NULL
                        THEN c.CustomIndustryName
                    ELSE
                        CASE c.Industry
                            WHEN 0 THEN 'Tech'
                            WHEN 1 THEN 'Finance'
                            WHEN 2 THEN 'Healthcare'
                            WHEN 3 THEN 'Retail'
                            ELSE 'Other'
                        END
                END AS Industry,
                SUM(o.TotalAmount) AS Revenue
            FROM operations_Orders o
            JOIN sales_Leads l ON l.Id = o.LeadId
            JOIN sales_Contacts ct ON ct.Id = l.ContactId
            JOIN operations_Companies c ON c.Id = ct.CompanyId
            WHERE o.CreatedAt >= @startDate
              AND o.CreatedAt < @endDate
            GROUP BY
                CASE
                    WHEN c.Industry = 4 AND c.CustomIndustryName IS NOT NULL
                        THEN c.CustomIndustryName
                    ELSE
                        CASE c.Industry
                            WHEN 0 THEN 'Tech'
                            WHEN 1 THEN 'Finance'
                            WHEN 2 THEN 'Healthcare'
                            WHEN 3 THEN 'Retail'
                            ELSE 'Other'
                        END
                END
            ORDER BY Revenue DESC;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        var list = new List<RevenueByIndustry>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new RevenueByIndustry(reader.GetString("Industry"), reader.GetDecimal("Revenue"))
            );
        }

        return list;
    }

    public async Task<IReadOnlyList<DailyLoggedLeads>> GetDailyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesRepId = null,
        long? managerId = null
    )
    {
        var sql = $"""
            SELECT
                DATE(l.CreatedAt) AS LogDate,
                COUNT(*) AS Count
            FROM sales_Leads l
            JOIN operations_Employees e ON e.Id = l.SalesRepId
            WHERE l.CreatedAt >= @startDate
                 AND l.CreatedAt < @endDate
            """;

        if (salesRepId.HasValue)
        {
            sql += " AND l.SalesRepId = @salesRepId ";
        }

        if (managerId.HasValue)
        {
            sql += " AND e.ManagerId = @managerId ";
        }

        sql += " GROUP BY DATE(l.CreatedAt) ORDER BY LogDate;";

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesRepId.HasValue)
        {
            cmd.AddParameter("@salesRepId", salesRepId.Value);
        }

        if (managerId.HasValue)
        {
            cmd.AddParameter("@managerId", managerId.Value);
        }

        var list = new List<DailyLoggedLeads>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(new DailyLoggedLeads(reader.GetDateTime("LogDate"), reader.GetInt32("Count")));
        }

        return list;
    }

    public async Task<IReadOnlyList<MonthlyLoggedLeads>> GetMonthlyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken,
        long? salesRepId = null
    )
    {
        var sql = $"""
            SELECT
                YEAR(l.CreatedAt) AS Year,
                MONTH(l.CreatedAt) AS Month,
                COUNT(*) AS Count
            FROM sales_Leads l
            WHERE l.CreatedAt >= @startDate
                AND l.CreatedAt < @endDate
            """;

        if (salesRepId.HasValue)
        {
            sql += " AND l.SalesRepId = @salesRepId ";
        }

        sql += " GROUP BY YEAR(l.CreatedAt), MONTH(l.CreatedAt) ORDER BY Year, Month;";

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesRepId.HasValue)
        {
            cmd.AddParameter("@salesRepId", salesRepId.Value);
        }

        var list = new List<MonthlyLoggedLeads>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new MonthlyLoggedLeads(
                    reader.GetInt32("Year"),
                    reader.GetInt32("Month"),
                    reader.GetInt32("Count")
                )
            );
        }

        return list;
    }

    public async Task<decimal?> GetAverageFollowUpsUntilDecision(
        CancellationToken cancellationToken
    )
    {
        var sql = $"""
            SELECT
                AVG(followup_count) AS AvgFollowUps
            FROM (
                SELECT
                    l.Id,
                    COUNT(f.Id) AS followup_count
                FROM sales_Leads l
                LEFT JOIN sales_FollowUps f ON f.LeadId = l.Id
                WHERE l.Status IN (@won, @lost)
                GROUP BY l.Id
            ) tmp;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@won", (int)LeadStatus.Won);
        cmd.AddParameter("@lost", (int)LeadStatus.Lost);

        try
        {
            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return result == DBNull.Value ? null : Convert.ToDecimal(result);
        }
        finally
        {
            await cmd.Connection!.DisposeAsync();
        }
    }

    public async Task InsertMonthlySummary(
        int year,
        int month,
        string payload,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            INSERT INTO analytics_MonthlySummaries (Year, Month, GeneratedAt, Payload)
            VALUES (@year, @month, @generatedAt, @payload)
            ON DUPLICATE KEY UPDATE Payload = @payload;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@year", year);
        cmd.AddParameter("@month", month);
        cmd.AddParameter("@generatedAt", DateTime.UtcNow);
        cmd.AddParameter("@payload", payload);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    public async Task<string?> GetMonthlySummaryPayload(
        int year,
        int month,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT Payload
            FROM analytics_MonthlySummaries
            WHERE Year = @year AND Month = @month;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@year", year);
        cmd.AddParameter("@month", month);

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        if (await reader.ReadAsync(cancellationToken))
        {
            return reader.GetString("Payload");
        }

        return null;
    }

    public async Task<IReadOnlyList<ActivityRow>> GetActivityReport(
        long employeeId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT 
                l.CreatedAt AS ActivityDateTime,
                'Pitch' AS ActivityType,
                ct.Name AS LeadName,
                ct.Email AS LeadEmail
            FROM sales_Leads l
            JOIN sales_Contacts ct ON ct.Id = l.ContactId
            WHERE l.SalesRepId = @employeeId
              AND l.CreatedAt >= @startDate
              AND l.CreatedAt < @endDate

            UNION ALL

            SELECT 
                o.CreatedAt AS ActivityDateTime,
                'Close' AS ActivityType,
                ct.Name AS LeadName,
                ct.Email AS LeadEmail
            FROM operations_Orders o
            JOIN sales_Leads l ON l.Id = o.LeadId
            JOIN sales_Contacts ct ON ct.Id = l.ContactId
            WHERE l.SalesRepId = @employeeId
              AND o.CreatedAt >= @startDate
              AND o.CreatedAt < @endDate

            UNION ALL

            SELECT 
                f.CompletedAt AS ActivityDateTime,
                'FollowUp' AS ActivityType,
                ct.Name AS LeadName,
                ct.Email AS LeadEmail
            FROM sales_FollowUps f
            JOIN sales_Leads l ON l.Id = f.LeadId
            JOIN sales_Contacts ct ON ct.Id = l.ContactId
            WHERE l.SalesRepId = @employeeId
              AND f.CompletedAt IS NOT NULL
              AND f.CompletedAt >= @startDate
              AND f.CompletedAt < @endDate;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@employeeId", employeeId);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        var list = new List<ActivityRow>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new ActivityRow(
                    reader.GetDateTime("ActivityDateTime"),
                    reader.GetString("ActivityType"),
                    reader.GetString("LeadName"),
                    reader.GetString("LeadEmail")
                )
            );
        }

        return list.OrderBy(x => x.DateTime).ToList();
    }

    public async Task UpsertQuarterlyLeaderboard(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            INSERT INTO analytics_Leaderboard (
              PeriodStart, 
              PeriodEnd, 
              EmployeeId, 
              Revenue
            )
            SELECT
                @start,
                @end,
                o.SalesRepId,
                SUM(o.TotalAmount)
            FROM operations_Orders o
            WHERE o.CreatedAt >= @start AND o.CreatedAt < @end
            GROUP BY o.SalesRepId
            ON DUPLICATE KEY UPDATE
                Revenue = VALUES(Revenue);
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@start", start);
        cmd.AddParameter("@end", end);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    public async Task RebuildQuarterlyLeaderboard(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        await DeleteQuarterlyLeaderboard(start, end, cancellationToken);
        await UpsertQuarterlyLeaderboard(start, end, cancellationToken);
    }

    private async Task DeleteQuarterlyLeaderboard(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            DELETE
            FROM analytics_Leaderboard
            WHERE PeriodStart = @start
                AND PeriodEnd = @end;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@start", start);
        cmd.AddParameter("@end", end);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    public async Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardRows(
        DateTime start,
        CancellationToken cancellationToken
    )
    {
        var sql = """
              SELECT EmployeeId, Revenue
              FROM analytics_Leaderboard
              WHERE PeriodStart = @start;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@start", start);

        var list = new List<LeaderboardRow>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new LeaderboardRow(reader.GetInt64("EmployeeId"), reader.GetDecimal("Revenue"))
            );
        }

        return list;
    }

    public async Task<IReadOnlyList<QuarterlyLeaderboardEntry>> GetQuarterlyLeaderboard(
        DateTime periodStart,
        int limit,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT
                l.EmployeeId,
                e.Name AS EmployeeName,
                e.Role AS EmployeeRole,
                e.ManagerId,
                m.Name AS ManagerName,
                l.Revenue
            FROM analytics_Leaderboard l
            JOIN operations_Employees e ON e.Id = l.EmployeeId
            LEFT JOIN operations_Employees m ON m.Id = e.ManagerId
            WHERE l.PeriodStart = @periodStart
            ORDER BY l.Revenue DESC, l.EmployeeId ASC
            LIMIT @limit;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@periodStart", periodStart.Date);
        cmd.AddParameter("@limit", limit);

        var list = new List<QuarterlyLeaderboardEntry>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        var rank = 1;
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(
                new QuarterlyLeaderboardEntry(
                    reader.GetInt64("EmployeeId"),
                    reader.GetString("EmployeeName"),
                    (EmployeeRole)reader.GetInt16("EmployeeRole"),
                    reader.GetNullableInt64("ManagerId"),
                    reader.GetNullableString("ManagerName"),
                    reader.GetDecimal("Revenue"),
                    rank++
                )
            );
        }

        return list;
    }

    public async Task CreateActivityReportEntry(
        string reportId,
        long employeeId,
        long requestedBy,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            INSERT INTO analytics_ActivityReports (
                ReportId,
                EmployeeId,
                RequestedBy,
                StartDate,
                EndDate,
                Status,
                CreatedAt
            )
            VALUES (
                @reportId,
                @employeeId,
                @requestedBy,
                @startDate,
                @endDate,
                @status,
                @createdAt
            );
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@reportId", reportId);
        cmd.AddParameter("@employeeId", employeeId);
        cmd.AddParameter("@requestedBy", requestedBy);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);
        cmd.AddParameter("@status", (int)ActivityReportStatus.Queued);
        cmd.AddParameter("@createdAt", DateTime.UtcNow);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    public async Task MarkActivityReportProcessing(
        string reportId,
        CancellationToken cancellationToken
    )
    {
        await UpdateActivityReportStatus(
            reportId,
            (int)ActivityReportStatus.Processing,
            cancellationToken
        );
    }

    public async Task MarkActivityReportCompleted(
        string reportId,
        string filePath,
        string fileName,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            UPDATE analytics_ActivityReports
            SET Status = @status,
                FilePath = @filePath,
                FileName = @fileName,
                ErrorMessage = NULL,
                CompletedAt = @completedAt
            WHERE ReportId = @reportId;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@reportId", reportId);
        cmd.AddParameter("@status", (int)ActivityReportStatus.Completed);
        cmd.AddParameter("@filePath", filePath);
        cmd.AddParameter("@fileName", fileName);
        cmd.AddParameter("@completedAt", DateTime.UtcNow);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    public async Task MarkActivityReportFailed(
        string reportId,
        string errorMessage,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            UPDATE analytics_ActivityReports
            SET Status = @status,
                ErrorMessage = @errorMessage,
                CompletedAt = @completedAt
            WHERE ReportId = @reportId;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@reportId", reportId);
        cmd.AddParameter("@status", (int)ActivityReportStatus.Failed);
        cmd.AddParameter("@errorMessage", errorMessage);
        cmd.AddParameter("@completedAt", DateTime.UtcNow);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    public async Task<ActivityReportRecord?> GetActivityReportById(
        string reportId,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT
                ar.ReportId,
                ar.EmployeeId,
                e.Name AS EmployeeName,
                ar.RequestedBy,
                ar.StartDate,
                ar.EndDate,
                ar.Status,
                ar.FilePath,
                ar.FileName,
                ar.ErrorMessage,
                ar.CreatedAt,
                ar.CompletedAt
            FROM analytics_ActivityReports ar
            LEFT JOIN operations_Employees e ON e.Id = ar.EmployeeId
            WHERE ar.ReportId = @reportId;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@reportId", reportId);

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new ActivityReportRecord(
            reader.GetValue(reader.GetOrdinal("ReportId")).ToString()!,
            reader.GetInt64("EmployeeId"),
            reader.GetNullableString("EmployeeName"),
            reader.GetInt64("RequestedBy"),
            reader.GetDateTime("StartDate"),
            reader.GetDateTime("EndDate"),
            (ActivityReportStatus)reader.GetInt16("Status"),
            reader.GetNullableString("FilePath"),
            reader.GetNullableString("FileName"),
            reader.GetNullableString("ErrorMessage"),
            reader.GetDateTime("CreatedAt"),
            reader.GetNullableDateTime("CompletedAt")
        );
    }

    public async Task<PagedResult<ActivityReportRecord>> GetActivityReportsRequestedBy(
        long requestedBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sortBy = null,
        SortDirection sortDirection = SortDirection.Desc
    )
    {
        var orderBy = SqlSortBuilder.Build(
            sortBy,
            sortDirection,
            ActivityReportSortColumns,
            "ar.CreatedAt DESC, ar.ReportId DESC",
            "ar.ReportId DESC"
        );

        var sql = $"""
            SELECT
                ar.ReportId,
                ar.EmployeeId,
                e.Name AS EmployeeName,
                ar.RequestedBy,
                ar.StartDate,
                ar.EndDate,
                ar.Status,
                ar.FilePath,
                ar.FileName,
                ar.ErrorMessage,
                ar.CreatedAt,
                ar.CompletedAt
            FROM analytics_ActivityReports ar
            LEFT JOIN operations_Employees e ON e.Id = ar.EmployeeId
            WHERE ar.RequestedBy = @requestedBy
            ORDER BY {orderBy}
            LIMIT @limit OFFSET @offset;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@requestedBy", requestedBy);
        cmd.AddParameter("@limit", pageSize);
        cmd.AddParameter("@offset", (page - 1) * pageSize);

        var totalCount = await CountActivityReportsRequestedBy(requestedBy, cancellationToken);

        var reports = new List<ActivityReportRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            reports.Add(
                new ActivityReportRecord(
                    reader.GetValue(reader.GetOrdinal("ReportId")).ToString()!,
                    reader.GetInt64("EmployeeId"),
                    reader.GetNullableString("EmployeeName"),
                    reader.GetInt64("RequestedBy"),
                    reader.GetDateTime("StartDate"),
                    reader.GetDateTime("EndDate"),
                    (ActivityReportStatus)reader.GetInt16("Status"),
                    reader.GetNullableString("FilePath"),
                    reader.GetNullableString("FileName"),
                    reader.GetNullableString("ErrorMessage"),
                    reader.GetDateTime("CreatedAt"),
                    reader.GetNullableDateTime("CompletedAt")
                )
            );
        }

        return new PagedResult<ActivityReportRecord>(reports, page, pageSize, totalCount);
    }

    private async Task<int> CountActivityReportsRequestedBy(
        long requestedBy,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT COUNT(*)
            FROM analytics_ActivityReports
            WHERE RequestedBy = @requestedBy;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@requestedBy", requestedBy);

        return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<int> CountActiveActivityReports(
        long requestedBy,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT COUNT(*)
            FROM analytics_ActivityReports
            WHERE RequestedBy = @requestedBy
              AND Status IN (@queued, @processing);
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@requestedBy", requestedBy);
        cmd.AddParameter("@queued", (int)ActivityReportStatus.Queued);
        cmd.AddParameter("@processing", (int)ActivityReportStatus.Processing);

        var result = await cmd.ExecuteScalarAsync(cancellationToken);

        try
        {
            return Convert.ToInt32(result);
        }
        finally
        {
            await cmd.Connection!.DisposeAsync();
        }
    }

    public async Task<IReadOnlyList<ActivityReportRecord>> GetCompletedActivityReportsBefore(
        DateTime cutoff,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            SELECT
                ReportId,
                EmployeeId,
                RequestedBy,
                StartDate,
                EndDate,
                Status,
                FilePath,
                FileName,
                ErrorMessage,
                CreatedAt,
                CompletedAt
            FROM analytics_ActivityReports
            WHERE CompletedAt IS NOT NULL
              AND CompletedAt < @cutoff
              AND Status IN (@completed, @failed);
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@cutoff", cutoff);
        cmd.AddParameter("@completed", (int)ActivityReportStatus.Completed);
        cmd.AddParameter("@failed", (int)ActivityReportStatus.Failed);

        var reports = new List<ActivityReportRecord>();

        await using var reader = await cmd.ExecuteReaderAsync(
            CommandBehavior.CloseConnection,
            cancellationToken
        );

        while (await reader.ReadAsync(cancellationToken))
        {
            reports.Add(
                new ActivityReportRecord(
                    reader.GetValue(reader.GetOrdinal("ReportId")).ToString()!,
                    reader.GetInt64("EmployeeId"),
                    null,
                    reader.GetInt64("RequestedBy"),
                    reader.GetDateTime("StartDate"),
                    reader.GetDateTime("EndDate"),
                    (ActivityReportStatus)reader.GetInt16("Status"),
                    reader.GetNullableString("FilePath"),
                    reader.GetNullableString("FileName"),
                    reader.GetNullableString("ErrorMessage"),
                    reader.GetDateTime("CreatedAt"),
                    reader.GetNullableDateTime("CompletedAt")
                )
            );
        }

        return reports;
    }

    public async Task<int> HardDeleteActivityReports(
        IEnumerable<string> reportIds,
        CancellationToken cancellationToken
    )
    {
        var ids = reportIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return 0;
        }

        var parameterNames = ids.Select((_, index) => $"@reportId{index}").ToArray();
        var sql = $"""
            DELETE
            FROM analytics_ActivityReports
            WHERE ReportId IN ({string.Join(", ", parameterNames)});
            """;

        await using var cmd = await CreateCommand(sql);
        for (var i = 0; i < ids.Length; i++)
        {
            cmd.AddParameter(parameterNames[i], ids[i]);
        }

        try
        {
            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            await cmd.Connection!.DisposeAsync();
        }
    }

    private async Task<DbCommand> CreateCommand(string sql)
    {
        var conn = await dbConnectionFactory.OpenConnectionAsync();
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd;
    }

    private async Task UpdateActivityReportStatus(
        string reportId,
        int status,
        CancellationToken cancellationToken
    )
    {
        var sql = """
            UPDATE analytics_ActivityReports
            SET Status = @status,
                ErrorMessage = NULL
            WHERE ReportId = @reportId;
            """;

        await using var cmd = await CreateCommand(sql);
        cmd.AddParameter("@reportId", reportId);
        cmd.AddParameter("@status", status);

        await ExecuteNonQueryAndClose(cmd, cancellationToken);
    }

    private static async Task ExecuteNonQueryAndClose(
        DbCommand cmd,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            await cmd.Connection!.DisposeAsync();
        }
    }
}
