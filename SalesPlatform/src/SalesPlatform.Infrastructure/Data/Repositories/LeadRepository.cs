using System.Data;
using System.Data.Common;
using SalesPlatform.Application.Leads.DTOs;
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
            cmd.AddParameter("@status", (int)lead.Status);
            cmd.AddParameter("@createdAt", lead.CreatedAt);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<LeadDto?> GetById(long id)
        {
            var sql = $"""
                SELECT 
                    l.Id,
                    con.Id AS ContactId,
                    con.Name AS ContactName,
                    con.Email AS ContactEmail,
                    com.Name AS CompanyName,
                    l.Status,
                    l.CreatedAt,
                    l.SalesRepId
                FROM sales_Leads l
                JOIN sales_Contacts con on con.Id = l.ContactId
                JOIN operations_Companies com ON com.Id = con.CompanyId
                WHERE l.Id = @id
                    AND l.IsDeleted = 0;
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

        public async Task<IReadOnlyList<LeadDto>> GetByContactId(long contactId)
        {
            var sql = $"""
                SELECT 
                    l.Id,
                    con.Id AS ContactId,
                    con.Name AS ContactName,
                    con.Email AS ContactEmail,
                    com.Name AS CompanyName,
                    l.Status,
                    l.CreatedAt,
                    l.SalesRepId
                FROM sales_Leads l
                JOIN sales_Contacts con on con.Id = l.ContactId
                JOIN operations_Companies com ON com.Id = con.CompanyId
                WHERE l.ContactId = @contactId
                    AND l.IsDeleted = 0;
                """;

            var list = new List<LeadDto>();
            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@contactId", contactId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructLead(reader));
            }

            return list;
        }

        public async Task<IReadOnlyList<LeadDto>> GetBySalesRepId(long salesRepId)
        {
            var sql = $"""
                SELECT
                    l.Id,
                    con.Id AS ContactId,
                    con.Name AS ContactName,
                    con.Email AS ContactEmail,
                    com.Name AS CompanyName,
                    l.Status,
                    l.CreatedAt,
                    l.SalesRepId
                FROM sales_Leads l
                JOIN sales_Contacts con ON con.Id = l.ContactId
                JOIN operations_Companies com ON com.Id = con.CompanyId
                WHERE l.SalesRepId = @salesRepId
                    AND l.IsDeleted = 0;
                """;

            var list = new List<LeadDto>();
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

        private static LeadDto ConstructLead(DbDataReader reader)
        {
            return new LeadDto(
                Id: reader.GetInt64("Id"),
                ContactId: reader.GetInt64("ContactId"),
                ContactName: reader.GetString("ContactName"),
                ContactEmail: reader.GetString("ContactEmail"),
                CompanyName: reader.GetString("CompanyName"),
                Status: (LeadStatus)reader.GetInt32("Status"),
                CreatedAt: reader.GetDateTime("CreatedAt"),
                SalesRepId: reader.GetInt64("SalesRepId")
            );
        }
    }
}
