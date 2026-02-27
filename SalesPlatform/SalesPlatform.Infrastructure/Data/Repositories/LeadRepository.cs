using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class LeadRepository(IDbConnectionFactory dbConnectionFactory) : ILeadRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

        public async Task<long> Create(Lead lead)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                INSERT INTO sales_Leads (ContactId, SalesRepId, Status, CreatedAt)
                VALUES (@contactId, @salesRepId, @status, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@contactId", lead.ContactId);
            cmd.AddParameter("@salesRepId", lead.SalesRepId);
            cmd.AddParameter("@status", (int)LeadStatus.Contacted);
            cmd.AddParameter("@createdAt", lead.CreatedAt);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<Lead?> GetById(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, ContactId, SalesRepId, Status, CreatedAt
                FROM sales_Leads
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructLead(reader);
        }

        public async Task<IReadOnlyList<Lead>> GetByContactId(long contactId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, ContactId, SalesRepId, Status, CreatedAt
                FROM sales_Leads
                WHERE ContactId = @contactId;
                """;

            var list = new List<Lead>();
            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@contactId", contactId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructLead(reader));
            }

            return list;
        }

        public async Task<IReadOnlyList<Lead>> GetBySalesRepId(long salesRepId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, ContactId, SalesRepId, Status, CreatedAt
                FROM sales_Leads
                WHERE SalesRepId = @salesRepId;
                """;

            var list = new List<Lead>();
            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@salesRepId", salesRepId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructLead(reader));
            }

            return list;
        }

        public async Task UpdateStatus(long id, LeadStatus status)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                UPDATE sales_Leads
                SET Status = @status
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@status", (int)status);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task Delete(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                DELETE FROM sales_Leads 
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        private static Lead ConstructLead(DbDataReader reader)
        {
            return new Lead
            {
                Id = reader.GetInt64("Id"),
                ContactId = reader.GetInt64("ContactId"),
                SalesRepId = reader.GetInt64("SalesRepId"),
                Status = (LeadStatus)reader.GetByte("Status"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}
