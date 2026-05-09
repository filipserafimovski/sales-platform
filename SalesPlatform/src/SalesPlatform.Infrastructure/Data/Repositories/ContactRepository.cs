using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public sealed class ContactRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IContactRepository
    {
        private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
            string,
            string
        >(StringComparer.OrdinalIgnoreCase)
        {
            ["Name"] = "con.Name",
            ["LastContactedOn"] = "con.LastContactedOn",
        };

        public async Task<long> Create(Contact contact, CancellationToken cancellationToken)
        {
            var sql = """
                INSERT INTO sales_Contacts
                    (CompanyId, Name, Email, Phone, CreatedBy, LastContactedOn, CreatedAt)
                VALUES
                    (@companyId, @name, @email, @phone, @createdBy, @lastContactedOn, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", contact.CompanyId);
            cmd.AddParameter("@name", contact.Name);
            cmd.AddParameter("@email", contact.Email);
            cmd.AddParameter("@phone", contact.Phone);
            cmd.AddParameter("@createdBy", contact.CreatedBy);
            cmd.AddParameter("@lastContactedOn", contact.LastContactedOn);
            cmd.AddParameter("@createdAt", contact.CreatedAt);

            var id = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(id);
        }

        public async Task<Contact?> GetById(
            long id,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        )
        {
            var sb = new StringBuilder();
            AppendContactSelect(sb);

            sb.AppendLine(
                """
                WHERE con.Id = @id
                    AND con.IsDeleted = @deletedOnly;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@deletedOnly", deletedOnly);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return ConstructContact(reader);
            }

            return null;
        }

        public async Task<PagedResult<ContactDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            bool deletedOnly = false,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search)
                ? null
                : $"%{search.Trim().ToLowerInvariant()}%";

            var sb = new StringBuilder();

            AppendContactSelect(sb, asDto: true);

            sb.AppendLine("WHERE con.IsDeleted = @deletedOnly");

            AppendContactSearchPredicate(sb, includeCompanyName: true);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "con.Name ASC, con.Id ASC",
                "con.Id ASC"
            );
            sb.AppendLine($"ORDER BY {orderBy}");

            sb.AppendLine("LIMIT @limit OFFSET @offset;");

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var totalCount = await CountContacts(deletedOnly, normalizedSearch, cancellationToken);

            var list = new List<ContactDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructContactDto(reader));
            }

            return new PagedResult<ContactDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountContacts(
            bool deletedOnly,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM sales_Contacts con
                INNER JOIN operations_Companies com
                    ON con.CompanyId = com.Id
                WHERE con.IsDeleted = @deletedOnly
                """
            );
            AppendContactSearchPredicate(sql, includeCompanyName: true);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        private static void AppendContactSearchPredicate(StringBuilder sql, bool includeCompanyName)
        {
            sql.AppendLine();
            sql.AppendLine(
                """
                AND (
                    @search IS NULL
                    OR LOWER(con.Name) LIKE @search
                    OR LOWER(con.Email) LIKE @search
                    OR LOWER(COALESCE(con.Phone, '')) LIKE @search
                """
            );

            if (includeCompanyName)
            {
                sql.AppendLine("OR LOWER(com.Name) LIKE @search");
            }

            sql.AppendLine(")");
        }

        public async Task<ContactDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();
            AppendContactSelect(sb, asDto: true);

            sb.AppendLine(
                """
                WHERE con.Id = @id
                    AND con.IsDeleted = 0;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return ConstructContactDto(reader);
            }

            return null;
        }

        public async Task<PagedResult<ContactDto>> GetByCompanyId(
            long companyId,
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

            var sb = new StringBuilder();
            AppendContactSelect(sb, asDto: true);
            sb.AppendLine(
                """
                WHERE con.CompanyId = @companyId
                    AND con.IsDeleted = 0
                """
            );

            AppendContactSearchPredicate(sb, includeCompanyName: false);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "con.Name ASC, con.Id ASC",
                "con.Id ASC"
            );
            sb.AppendLine($"ORDER BY {orderBy}");

            sb.AppendLine("LIMIT @limit OFFSET @offset;");

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@companyId", companyId);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var totalCount = await CountContactsByCompany(
                companyId,
                normalizedSearch,
                cancellationToken
            );

            var list = new List<ContactDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructContactDto(reader));
            }

            return new PagedResult<ContactDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountContactsByCompany(
            long companyId,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM sales_Contacts con
                WHERE con.CompanyId = @companyId
                    AND con.IsDeleted = 0
                """
            );
            AppendContactSearchPredicate(sql, includeCompanyName: false);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@companyId", companyId);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<IReadOnlyList<long>> GetIdsByCompanyId(
            long companyId,
            CancellationToken cancellationToken,
            bool includeSoftDeleted = false
        )
        {
            var sql = """
                SELECT Id
                FROM sales_Contacts
                WHERE CompanyId = @companyId
                    AND (@includeSoftDeleted = TRUE OR IsDeleted = 0)
                ORDER BY Id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", companyId);
            cmd.AddParameter("@includeSoftDeleted", includeSoftDeleted);

            var contactIds = new List<long>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                contactIds.Add(reader.GetInt64("Id"));
            }

            return contactIds;
        }

        public async Task<int> Update(Contact contact, CancellationToken cancellationToken)
        {
            var sql = """
                UPDATE sales_Contacts
                SET
                    Name = @name,
                    Email = @email,
                    Phone = @phone,
                    LastContactedOn = @lastContactedOn
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", contact.Id);
            cmd.AddParameter("@name", contact.Name);
            cmd.AddParameter("@email", contact.Email);
            cmd.AddParameter("@phone", contact.Phone);
            cmd.AddParameter("@lastContactedOn", contact.LastContactedOn);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> SoftDelete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE sales_Contacts 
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
                UPDATE sales_Contacts
                SET IsDeleted = 0
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDelete(long id, CancellationToken cancellationToken)
        {
            var sql = """
                DELETE
                FROM sales_Contacts
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<Contact?> GetByEmail(string email, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();
            AppendContactSelect(sb);

            sb.AppendLine(
                """
                WHERE con.Email = @email
                    AND con.IsDeleted = 0;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return ConstructContact(reader);
            }

            return null;
        }

        public async Task<bool> ExistsSoftDeletedByEmail(
            string email,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT EXISTS (
                    SELECT 1
                    FROM sales_Contacts
                    WHERE Email = @email
                        AND IsDeleted = 1
                );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@email", email);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken)) == 1;
        }

        public async Task<int> UpdateLastContactedOn(
            long id,
            DateTime lastContactedOn,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE  sales_Contacts
                SET LastContactedOn = @lastContactedOn
                WHERE Id = @id
                 AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@lastContactedOn", lastContactedOn);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void AppendContactSelect(StringBuilder sb, bool asDto = false)
        {
            sb.AppendLine(
                """
                SELECT
                    con.Id,
                    con.CompanyId,
                    con.Name,
                    con.Email,
                    con.Phone,
                    con.LastContactedOn
                """
            );

            if (asDto)
            {
                sb.AppendLine(", com.Name AS CompanyName");
            }

            sb.AppendLine(
                """
                FROM sales_Contacts con
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    INNER JOIN operations_Companies com
                        ON con.CompanyId = com.Id
                    """
                );
            }
        }

        private static Contact ConstructContact(DbDataReader reader)
        {
            return new Contact()
            {
                Id = reader.GetInt64("Id"),
                CompanyId = reader.GetInt64("CompanyId"),
                Name = reader.GetString("Name"),
                Email = reader.GetString("Email"),
                Phone = reader.GetNullableString("Phone"),
                LastContactedOn = reader.GetNullableDateTime("LastContactedOn"),
            };
        }

        private static ContactDto ConstructContactDto(DbDataReader reader)
        {
            return new ContactDto(
                reader.GetInt64("Id"),
                reader.GetString("Name"),
                reader.GetString("Email"),
                reader.GetNullableString("Phone"),
                reader.GetString("CompanyName"),
                reader.GetNullableDateTime("LastContactedOn")
            );
        }
    }
}
