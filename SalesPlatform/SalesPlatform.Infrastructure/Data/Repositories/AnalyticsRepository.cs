using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Domain.Repositories;
using System.Data;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public class AnalyticsRepository(IDbConnectionFactory dbConnectionFactory) : IAnalyticsRepository
{
    private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;
    
    public async Task<IReadOnlyList<HighestGrossingProductDto>> GetHighestGrossingProducts(
        int limit,
        DateTime startDate,
        DateTime endDate
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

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

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);
        cmd.AddParameter("@limit", limit);

        var list = new List<HighestGrossingProductDto>();
        
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new HighestGrossingProductDto(
                reader.GetInt64("ProductId"),
                reader.GetString("ProductName"),
                reader.GetDecimal("Revenue")
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueBySalesRepDto>> GetRevenueBySalesRep(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
                   SELECT
                       o.SalesRepId,
                       SUM(o.TotalAmount) AS Revenue
                   FROM operations_Orders o
                   WHERE o.CreatedAt >= @startDate
                     AND o.CreatedAt < @endDate
                   """;

        if (salesRepId.HasValue)
        {
            sql += " AND o.SalesRepId = @salesRepId ";
        }

        sql += "GROUP BY o.SalesRepId ORDER BY Revenue DESC;";

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesRepId.HasValue)
        {
            cmd.AddParameter("@salesRepId", salesRepId.Value);
        }

        var list = new List<RevenueBySalesRepDto>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new RevenueBySalesRepDto(
                reader.GetInt64("SalesRepId"),
                reader.GetDecimal("Revenue")
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueBySalesManagerDto>> GetRevenueBySalesManager(
        DateTime startDate,
        DateTime endDate,
        long? salesManagerId = null
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
                   SELECT
                       e.ManagerId AS SalesManagerId,
                       SUM(o.TotalAmount) AS Revenue
                   FROM operations_Orders o
                   JOIN operations_Employees e ON e.Id = o.SalesRepId
                   WHERE o.CreatedAt >= @startDate
                     AND o.CreatedAt < @endDate
                   """;

        if (salesManagerId.HasValue)
        {
            sql += " AND e.ManagerId = @managerId ";
        }

        sql += " GROUP BY e.ManagerId ORDER BY Revenue DESC;";

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesManagerId.HasValue)
        {
            cmd.AddParameter("@managerId", salesManagerId.Value);
        }

        var list = new List<RevenueBySalesManagerDto>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new RevenueBySalesManagerDto(
                reader.GetInt64("SalesManagerId"),
                reader.GetDecimal("Revenue")
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueByCompanyDto>> GetRevenueByCompany(
        DateTime startDate,
        DateTime endDate
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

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

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        var list = new List<RevenueByCompanyDto>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new RevenueByCompanyDto(
                reader.GetInt64("CompanyId"),
                reader.GetString("CompanyName"),
                reader.GetDecimal("Revenue")
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<RevenueByIndustryDto>> GetRevenueByIndustry(
        DateTime startDate,
        DateTime endDate
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
                   SELECT
                       c.Industry,
                       SUM(o.TotalAmount) AS Revenue
                   FROM operations_Orders o
                   JOIN sales_Leads l ON l.Id = o.LeadId
                   JOIN sales_Contacts ct ON ct.Id = l.ContactId
                   JOIN operations_Companies c ON c.Id = ct.CompanyId
                   WHERE o.CreatedAt >= @startDate
                     AND o.CreatedAt < @endDate
                   GROUP BY c.Industry
                   ORDER BY Revenue DESC;
                   """;

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        var list = new List<RevenueByIndustryDto>();
        
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new RevenueByIndustryDto(
                (CompanyIndustry)reader.GetInt16("Industry"),
                reader.GetDecimal("Revenue")
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<DailyLoggedLeadsDto>> GetDailyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

        var sql = $"""
                   SELECT
                       DATE(l.CreatedAt) AS LogDate,
                       COUNT(*) AS Count
                   FROM sales_Leads l
                   WHERE l.CreatedAt >= @startDate
                        AND l.CreatedAt < @endDate
                   """;

        if (salesRepId.HasValue)
        {
            sql += " AND l.SalesRepId = @salesRepId ";
        }

        sql += "GROUP BY DATE(l.CreatedAt) ORDER BY LogDate;";

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesRepId.HasValue)
        {
            cmd.AddParameter("@salesRepId", salesRepId.Value);
        }

        var list = new List<DailyLoggedLeadsDto>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new DailyLoggedLeadsDto(
                reader.GetDateTime("LogDate"),
                reader.GetInt32("Count")
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<MonthlyLoggedLeadsDto>> GetMonthlyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    )
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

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

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@startDate", startDate);
        cmd.AddParameter("@endDate", endDate);

        if (salesRepId.HasValue)
        {
            cmd.AddParameter("@salesRepId", salesRepId.Value);
        }

        var list = new List<MonthlyLoggedLeadsDto>();
        
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new MonthlyLoggedLeadsDto(
                reader.GetInt32("Year"),
                reader.GetInt32("Month"),
                reader.GetInt32("Count")
            ));
        }

        return list;
    }

    public async Task<decimal?> GetAverageFollowUpsUntilDecision()
    {
        await using var db = await _dbConnectionFactory.OpenConnectionAsync();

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

        await using var cmd = db.CreateCommand(sql);
        cmd.AddParameter("@won", (int)LeadStatus.Won);
        cmd.AddParameter("@lost", (int)LeadStatus.Lost);

        var result = await cmd.ExecuteScalarAsync();
        return result == DBNull.Value ? null : Convert.ToDecimal(result);
    }
}