using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Leads.DTOs;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class LeadRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            ILeadRepository
    {
        private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
            string,
            string
        >(StringComparer.OrdinalIgnoreCase)
        {
            ["CreatedAt"] = "l.CreatedAt",
            ["Status"] = "l.Status",
        };

        public async Task<long> Create(Lead lead, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO sales_Leads (ContactId, SalesRepId, Status, CreatedAt)
                VALUES (@contactId, @salesRepId, @status, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", lead.ContactId);
            cmd.AddParameter("@salesRepId", lead.SalesRepId);
            cmd.AddParameter("@status", (int)lead.Status);
            cmd.AddParameter("@createdAt", lead.CreatedAt);

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        public async Task<LeadDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);
            sb.AppendLine(
                """
                WHERE l.Id = @id
                AND l.IsDeleted = 0;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructLeadDto(reader);
        }

        public async Task<Lead?> GetById(
            long id,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        )
        {
            var sb = new StringBuilder();

            AppendLeadSelect(sb);
            sb.AppendLine(
                """
                WHERE l.Id = @id
                AND l.IsDeleted = @deletedOnly;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@deletedOnly", deletedOnly);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructLeadEntity(reader);
        }

        public async Task<PagedResult<LeadDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            bool deletedOnly = false,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);

            sb.AppendLine(
                """
                WHERE l.IsDeleted = @deletedOnly
                """
            );

            AppendLeadSearchPredicate(sb, includeEmployeeName: true);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "l.CreatedAt DESC, l.Id DESC",
                "l.Id DESC"
            );
            sb.AppendLine($"ORDER BY {orderBy}");

            sb.AppendLine("LIMIT @limit OFFSET @offset;");

            var totalCount = await CountLeads(deletedOnly, normalizedSearch, cancellationToken);

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var list = new List<LeadDto>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructLeadDto(reader));
            }

            return new PagedResult<LeadDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountLeads(
            bool deletedOnly,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM sales_Leads l
                JOIN sales_Contacts con ON con.Id = l.ContactId
                JOIN operations_Companies com ON com.Id = con.CompanyId
                JOIN operations_Employees emp ON emp.Id = l.SalesRepId
                WHERE l.IsDeleted = @deletedOnly
                """
            );
            AppendLeadSearchPredicate(sql, includeEmployeeName: true);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        private static void AppendLeadSearchPredicate(StringBuilder sql, bool includeEmployeeName)
        {
            sql.AppendLine();
            sql.AppendLine(
                """
                AND (
                    @search IS NULL
                    OR con.Name LIKE @search
                    OR con.Email LIKE @search
                    OR com.Name LIKE @search
                """
            );

            if (includeEmployeeName)
            {
                sql.AppendLine("    OR emp.Name LIKE @search");
            }

            sql.AppendLine(
                """
                )
                """
            );
        }

        public async Task<PagedResult<LeadDto>> GetByContactId(
            long contactId,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        )
        {
            var countSql = """
                SELECT COUNT(*)
                FROM sales_Leads l
                WHERE l.ContactId = @contactId
                AND l.IsDeleted = 0;
                """;

            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);
            sb.AppendLine(
                """
                WHERE l.ContactId = @contactId
                AND l.IsDeleted = 0
                ORDER BY l.CreatedAt DESC, l.Id DESC
                LIMIT @limit OFFSET @offset;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@contactId", contactId);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            await using var countCmd = await CreateCommand(countSql, cancellationToken);
            countCmd.AddParameter("@contactId", contactId);
            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            var list = new List<LeadDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructLeadDto(reader));
            }

            return new PagedResult<LeadDto>(list, page, pageSize, totalCount);
        }

        public async Task<PagedResult<ContactLeadHistoryDto>> GetContactLeadHistory(
            long contactId,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT
                    l.Id AS LeadId,
                    l.SalesRepId,
                    emp.Name AS SalesRepName,
                    l.CreatedAt,
                    (
                        SELECT MAX(f.CompletedAt)
                        FROM sales_FollowUps f
                        WHERE f.LeadId = l.Id
                            AND f.CompletedAt IS NOT NULL
                            AND f.IsDeleted = 0
                    ) AS LastCompletedFollowUpAt,
                    l.Status = @won AS IsWon
                FROM sales_Leads l
                JOIN operations_Employees emp ON emp.Id = l.SalesRepId
                WHERE l.ContactId = @contactId
                    AND l.IsDeleted = 0
                ORDER BY l.CreatedAt DESC, l.Id DESC
                LIMIT @limit OFFSET @offset;
                """;

            var totalCount = await CountContactLeadHistory(contactId, cancellationToken);

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);
            cmd.AddParameter("@won", (int)LeadStatus.Won);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var list = new List<ContactLeadHistoryDto>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructContactLeadHistoryDto(reader));
            }

            return new PagedResult<ContactLeadHistoryDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountContactLeadHistory(
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT COUNT(*)
                FROM sales_Leads
                WHERE ContactId = @contactId
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<PagedResult<LeadDto>> GetBySalesRepId(
            long salesRepId,
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);

            sb.AppendLine(
                """
                WHERE l.SalesRepId = @salesRepId
                AND l.IsDeleted = 0
                """
            );

            AppendLeadSearchPredicate(sb, includeEmployeeName: false);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "l.CreatedAt DESC, l.Id DESC",
                "l.Id DESC"
            );
            sb.AppendLine($"ORDER BY {orderBy}");

            sb.AppendLine("LIMIT @limit OFFSET @offset;");

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var totalCount = await CountSalesRepLeads(
                salesRepId,
                normalizedSearch,
                cancellationToken
            );

            var list = new List<LeadDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructLeadDto(reader));
            }

            return new PagedResult<LeadDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountSalesRepLeads(
            long salesRepId,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM sales_Leads l
                JOIN sales_Contacts con ON con.Id = l.ContactId
                JOIN operations_Companies com ON com.Id = con.CompanyId
                WHERE l.SalesRepId = @salesRepId
                AND l.IsDeleted = 0
                """
            );
            AppendLeadSearchPredicate(sql, includeEmployeeName: false);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task UpdateStatus(
            long id,
            LeadStatus status,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE sales_Leads
                SET Status = @status
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@status", (int)status);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> SoftDelete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE sales_Leads 
                SET IsDeleted = 1 
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> Restore(long id, CancellationToken cancellationToken)
        {
            var sql = """
                UPDATE sales_Leads
                SET IsDeleted = 0
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<long>> GetIdsByContactId(
            long contactId,
            CancellationToken cancellationToken,
            bool includeSoftDeleted = false
        )
        {
            var sql = """
                SELECT Id
                FROM sales_Leads
                WHERE ContactId = @contactId
                    AND (@includeSoftDeleted = TRUE OR IsDeleted = 0)
                ORDER BY Id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);
            cmd.AddParameter("@includeSoftDeleted", includeSoftDeleted);

            var leadIds = new List<long>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                leadIds.Add(reader.GetInt64("Id"));
            }

            return leadIds;
        }

        public async Task<int> HardDelete(long id, CancellationToken cancellationToken)
        {
            var sql = """
                DELETE
                FROM sales_Leads
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> ClearInactiveLeads(CancellationToken cancellationToken)
        {
            var sql = """
                    UPDATE sales_Leads l
                    LEFT JOIN (
                        SELECT 
                            LeadId,
                            MAX(CompletedAt) AS LastActivityDate
                        FROM sales_FollowUps
                        WHERE CompletedAt IS NOT NULL
                        GROUP BY LeadId
                    ) f ON f.LeadId = l.Id
                    SET l.Status = @lost
                    WHERE l.Status NOT IN (@lost, @won)
                      AND (
                            f.LastActivityDate IS NULL 
                            OR f.LastActivityDate < @cutoffDate
                          );
                """;

            var cutoff = DateTime.UtcNow.AddDays(-LeadConstants.LeadInactivityThreshold);

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@lost", (int)LeadStatus.Lost);
            cmd.AddParameter("@won", (int)LeadStatus.Won);
            cmd.AddParameter("@cutoffDate", cutoff);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void AppendLeadSelect(StringBuilder sb, bool asDto = false)
        {
            sb.AppendLine(
                """
                SELECT
                    l.Id,
                    l.ContactId,
                    l.SalesRepId,
                    l.Status,
                    l.CreatedAt
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    , con.Name AS ContactName,
                      con.Email AS ContactEmail,
                      com.Name AS CompanyName,
                      emp.Name AS SalesRepName
                    """
                );
            }

            sb.AppendLine(
                """
                FROM sales_Leads l
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    JOIN sales_Contacts con on con.Id = l.ContactId
                    JOIN operations_Companies com ON com.Id = con.CompanyId
                    JOIN operations_Employees emp ON emp.Id = l.SalesRepId
                    """
                );
            }
        }

        private static Lead ConstructLeadEntity(DbDataReader reader)
        {
            return new Lead
            {
                Id = reader.GetInt64("Id"),
                ContactId = reader.GetInt64("ContactId"),
                SalesRepId = reader.GetInt64("SalesRepId"),
                Status = (LeadStatus)reader.GetInt32("Status"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }

        private static LeadDto ConstructLeadDto(DbDataReader reader)
        {
            var status = (LeadStatus)reader.GetInt32("Status");
            return new LeadDto(
                Id: reader.GetInt64("Id"),
                ContactName: reader.GetString("ContactName"),
                ContactEmail: reader.GetString("ContactEmail"),
                CompanyName: reader.GetString("CompanyName"),
                Status: status.ToString(),
                CreatedAt: reader.GetDateTime("CreatedAt"),
                SalesRepName: reader.GetString("SalesRepName")
            );
        }

        private static ContactLeadHistoryDto ConstructContactLeadHistoryDto(DbDataReader reader)
        {
            return new ContactLeadHistoryDto(
                LeadId: reader.GetInt64("LeadId"),
                SalesRepId: reader.GetInt64("SalesRepId"),
                SalesRepName: reader.GetString("SalesRepName"),
                CreatedAt: reader.GetDateTime("CreatedAt"),
                LastCompletedFollowUpAt: reader.GetNullableDateTime("LastCompletedFollowUpAt"),
                IsWon: reader.GetBoolean("IsWon")
            );
        }
    }
}
