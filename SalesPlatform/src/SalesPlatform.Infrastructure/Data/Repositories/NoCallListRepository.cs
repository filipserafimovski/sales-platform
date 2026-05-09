using System.Data;
using System.Data.Common;
using System.Text;
using MySqlConnector;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Domain.Constants;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class NoCallListRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            INoCallListRepository
    {
        private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
            string,
            string
        >(StringComparer.OrdinalIgnoreCase)
        {
            ["Entity"] = "COALESCE(con.Name, com.Name, '')",
            ["CreatedAt"] = "ncl.CreatedAt",
        };

        public async Task<long> AddCompanyEntry(
            long companyId,
            string reason,
            long createdBy,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                INSERT INTO sales_NoCallList (CompanyId, Reason, CreatedBy, CreatedAt)
                VALUES (@companyId, @reason, @createdBy, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", companyId);
            cmd.AddParameter("@reason", reason);
            cmd.AddParameter("@createdBy", createdBy);
            cmd.AddParameter("createdAt", DateTime.UtcNow);

            try
            {
                var result = await cmd.ExecuteScalarAsync(cancellationToken);
                return Convert.ToInt64(result);
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                throw new EntityAlreadyBlockedException("Company is already on the No-Call-List.");
            }
        }

        public async Task<long> AddContactEntry(
            long contactId,
            string reason,
            long createdBy,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                INSERT INTO sales_NoCallList (ContactId, Reason, CreatedBy, CreatedAt, ExpiresAt)
                VALUES (@contactId, @reason, @createdBy, @createdAt, @expiresAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);
            cmd.AddParameter("@reason", reason);
            cmd.AddParameter("@createdBy", createdBy);
            cmd.AddParameter("@createdAt", DateTime.UtcNow);
            cmd.AddParameter(
                "@expiresAt",
                DateTime.UtcNow.AddDays(LeadConstants.ContactCooldownDays)
            );

            try
            {
                var result = await cmd.ExecuteScalarAsync(cancellationToken);
                return Convert.ToInt64(result);
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                throw new EntityAlreadyBlockedException("Contact is already on the No-Call-List.");
            }
        }

        public async Task<NoCallListEntry?> GetByCompanyId(
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                SELECT Id, ContactId, CompanyId, Reason, CreatedAt, CreatedBy, ExpiresAt
                FROM sales_NoCallList
                WHERE CompanyId = @companyId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructNoCallListEntry(reader);
        }

        public async Task<NoCallListEntry?> GetByContactId(
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                SELECT Id, ContactId, CompanyId, Reason, CreatedAt, CreatedBy, ExpiresAt
                FROM sales_NoCallList
                WHERE ContactId = @contactId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructNoCallListEntry(reader);
        }

        public async Task HardDeleteEntry(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                DELETE 
                FROM sales_NoCallList 
                WHERE Id = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDeleteByContactId(
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE
                FROM sales_NoCallList
                WHERE ContactId = @contactId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDeleteByCompanyId(
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE
                FROM sales_NoCallList
                WHERE CompanyId = @companyId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", companyId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<bool> IsContactBlocked(
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM sales_NoCallList
                    WHERE ContactId = @contactId
                );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        public async Task<bool> IsCompanyBlocked(
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM sales_NoCallList
                    WHERE CompanyId = @companyId
                );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        public async Task<int> UpdateExpiresAt(
            long contactId,
            DateTime expiresAt,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                 UPDATE sales_NoCallList 
                 SET ExpiresAt = @expiresAt
                 WHERE ContactId = @contactId
                 AND ExpiresAt IS NOT NULL;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@contactId", contactId);
            cmd.AddParameter("@expiresAt", expiresAt);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> RemoveExpiringToday(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            var sql = """
                DELETE
                FROM sales_NoCallList
                WHERE ExpiresAt IS NOT NULL
                    AND ExpiresAt < @now;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@now", now);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<PagedResult<NoCallListEntryDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search)
                ? null
                : $"%{search.Trim().ToLowerInvariant()}%";

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "COALESCE(con.Name, com.Name, '') ASC, ncl.CreatedAt DESC, ncl.Id DESC",
                "ncl.Id DESC"
            );

            var sql = new StringBuilder(
                """
                SELECT
                 ncl.Id,
                 ncl.ContactId,
                 ncl.CompanyId,
                 ncl.Reason,
                 ncl.CreatedAt,
                 ncl.CreatedBy,
                 creator.Email AS CreatedByEmail,
                 ncl.ExpiresAt,
                 con.Name AS ContactName,
                 con.Email AS ContactEmail,
                 com.Name AS CompanyName
                FROM sales_NoCallList ncl
                LEFT JOIN sales_Contacts con
                    ON ncl.ContactId = con.Id
                LEFT JOIN operations_Companies com
                    ON com.Id = COALESCE(ncl.CompanyId, con.CompanyId)
                LEFT JOIN operations_Employees creator
                    ON creator.Id = ncl.CreatedBy
                """
            );

            AppendNoCallListSearchPredicate(sql);

            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var offset = (page - 1) * pageSize;
            var totalCount = await CountNoCallListEntries(normalizedSearch, cancellationToken);

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", offset);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            var results = new List<NoCallListEntryDto>();
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(ConstructNoCallListEntryDto(reader));
            }

            return new PagedResult<NoCallListEntryDto>(results, page, pageSize, totalCount);
        }

        private async Task<int> CountNoCallListEntries(
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM sales_NoCallList ncl
                LEFT JOIN sales_Contacts con
                    ON ncl.ContactId = con.Id
                LEFT JOIN operations_Companies com
                    ON com.Id = COALESCE(ncl.CompanyId, con.CompanyId)
                """
            );
            AppendNoCallListSearchPredicate(sql);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        private static void AppendNoCallListSearchPredicate(StringBuilder sql)
        {
            sql.AppendLine();
            sql.AppendLine(
                """
                WHERE @search IS NULL
                    OR LOWER(COALESCE(con.Name, '')) LIKE @search
                    OR LOWER(COALESCE(con.Email, '')) LIKE @search
                    OR LOWER(COALESCE(com.Name, '')) LIKE @search
                    OR LOWER(ncl.Reason) LIKE @search
                """
            );
        }

        private static NoCallListEntry ConstructNoCallListEntry(DbDataReader reader)
        {
            return new NoCallListEntry
            {
                Id = reader.GetInt64("Id"),
                ContactId = reader.IsDBNull("ContactId") ? null : reader.GetInt64("ContactId"),
                CompanyId = reader.IsDBNull("CompanyId") ? null : reader.GetInt64("CompanyId"),
                Reason = reader.GetString("Reason"),
                CreatedBy = reader.GetInt64("CreatedBy"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                ExpiresAt = reader.GetNullableDateTime("ExpiresAt"),
            };
        }

        private static NoCallListEntryDto ConstructNoCallListEntryDto(DbDataReader reader)
        {
            return new NoCallListEntryDto
            {
                Id = reader.GetInt64("Id"),
                ContactId = reader.GetNullableInt64("ContactId"),
                ContactName = reader.GetNullableString("ContactName"),
                ContactEmail = reader.GetNullableString("ContactEmail"),
                CompanyId = reader.GetNullableInt64("CompanyId"),
                CompanyName = reader.GetNullableString("CompanyName"),
                Reason = reader.GetString("Reason"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                CreatedBy = reader.GetInt64("CreatedBy"),
                CreatedByEmail = reader.GetNullableString("CreatedByEmail") ?? string.Empty,
                ExpiresAt = reader.GetNullableDateTime("ExpiresAt"),
            };
        }
    }
}
