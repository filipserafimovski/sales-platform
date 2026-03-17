using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class LeadRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            ILeadRepository
    {
        public async Task<long> Create(Lead lead)
        {
            var sql = $"""
                INSERT INTO sales_Leads (ContactId, SalesRepId, Status, CreatedAt)
                VALUES (@contactId, @salesRepId, @status, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@contactId", lead.ContactId);
            cmd.AddParameter("@salesRepId", lead.SalesRepId);
            cmd.AddParameter("@status", (int)LeadStatus.Contacted);
            cmd.AddParameter("@createdAt", lead.CreatedAt);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<Lead?> GetById(long id)
        {
            var sql = $"""
                SELECT Id, ContactId, SalesRepId, Status, CreatedAt
                FROM sales_Leads
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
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
            var sql = $"""
                SELECT Id, ContactId, SalesRepId, Status, CreatedAt
                FROM sales_Leads
                WHERE ContactId = @contactId
                    AND IsDeleted = 0;
                """;

            var list = new List<Lead>();
            await using var cmd = CreateCommand(sql);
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
            var sql = $"""
                SELECT Id, ContactId, SalesRepId, Status, CreatedAt
                FROM sales_Leads
                WHERE SalesRepId = @salesRepId
                    AND IsDeleted = 0;
                """;

            var list = new List<Lead>();
            await using var cmd = CreateCommand(sql);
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
            var sql = $"""
                UPDATE sales_Leads
                SET Status = @status
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@status", (int)status);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> Delete(long id)
        {
            var sql = $"""
                UPDATE sales_Leads 
                SET IsDeleted = 1 
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        private static Lead ConstructLead(DbDataReader reader)
        {
            return new Lead
            {
                Id = reader.GetInt64("Id"),
                ContactId = reader.GetInt64("ContactId"),
                SalesRepId = reader.GetInt64("SalesRepId"),
                Status = (LeadStatus)reader.GetByte("Status"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }
    }
}
