using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class NoCallListRepository(IDbConnectionFactory dbConnectionFactory) : INoCallListRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

        public async Task<long> AddCompanyEntry(long companyId, string reason, long createdBy)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                INSERT INTO sales_NoCallList (CompanyId, Reason, CreatedBy, CreatedAt)
                VALUES (@companyId, @reason, @createdBy, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);
            cmd.AddParameter("@reason", reason);
            cmd.AddParameter("@createdBy", createdBy);
            cmd.AddParameter("createdAt", DateTime.UtcNow);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<long> AddContactEntry(long contactId, string reason, long createdBy)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                INSERT INTO sales_NoCallList (ContactId, Reason, CreatedBy, CreatedAt)
                VALUES (@contactId, @reason, @createdBy, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@contactId", contactId);
            cmd.AddParameter("@reason", reason);
            cmd.AddParameter("@createdBy", createdBy);
            cmd.AddParameter("createdAt", DateTime.UtcNow);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<NoCallListEntry?> GetByCompanyId(long companyId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, ContactId, CompanyId, Reason, CreatedAt, CreatedBy
                FROM sales_NoCallList
                WHERE CompanyId = @companyId;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructNoCallListEntry(reader);
        }

        public async Task<NoCallListEntry?> GetByContactId(long contactId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, ContactId, CompanyId, Reason, CreatedAt, CreatedBy
                FROM sales_NoCallList
                WHERE ContactId = @contactId;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@contactId", contactId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructNoCallListEntry(reader);
        }

        public async Task RemoveEntry(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                DELETE 
                FROM sales_NoCallList 
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> IsContactBlocked(long contactId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM sales_NoCallList
                    WHERE ContactId = @contactId
                );
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@contactId", contactId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        public async Task<bool> IsCompanyBlocked(long companyId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM sales_NoCallList
                    WHERE CompanyId = @companyId
                );
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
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
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}
