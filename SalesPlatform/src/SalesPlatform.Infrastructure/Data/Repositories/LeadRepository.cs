using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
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
        public async Task<long> Create(Lead lead, CancellationToken cancellationToken)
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

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        public async Task<LeadDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);
            sb.AppendLine("WHERE l.Id = @id");
            sb.AppendLine("AND l.IsDeleted = 0;");

            await using var cmd = CreateCommand(sb.ToString());
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructLeadDto(reader);
        }

        public async Task<Lead?> GetById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();

            AppendLeadSelect(sb);
            sb.AppendLine("WHERE l.Id = @id");
            sb.AppendLine("AND l.IsDeleted = 0;");

            await using var cmd = CreateCommand(sb.ToString());
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructLeadEntity(reader);
        }

        public async Task<IReadOnlyList<LeadDto>> GetByContactId(
            long contactId,
            CancellationToken cancellationToken
        )
        {
            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);
            sb.AppendLine("WHERE l.ContactId = @contactId");
            sb.AppendLine("AND l.IsDeleted = 0;");

            await using var cmd = CreateCommand(sb.ToString());
            cmd.AddParameter("@contactId", contactId);

            var list = new List<LeadDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructLeadDto(reader));
            }

            return list;
        }

        public async Task<IReadOnlyList<LeadDto>> GetBySalesRepId(
            long salesRepId,
            CancellationToken cancellationToken
        )
        {
            var sb = new StringBuilder();

            AppendLeadSelect(sb, asDto: true);
            sb.AppendLine("WHERE l.SalesRepId = @salesRepId");
            sb.AppendLine("AND l.IsDeleted = 0;");

            await using var cmd = CreateCommand(sb.ToString());
            cmd.AddParameter("@salesRepId", salesRepId);

            var list = new List<LeadDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructLeadDto(reader));
            }

            return list;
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

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@status", (int)status);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> Delete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE sales_Leads 
                SET IsDeleted = 1 
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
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

            await using var cmd = CreateCommand(sql);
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

            sb.AppendLine("FROM sales_Leads l");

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
    }
}
