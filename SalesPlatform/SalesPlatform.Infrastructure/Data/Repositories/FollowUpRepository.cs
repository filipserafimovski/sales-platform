using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class FollowUpRepository(IUnitOfWork unitOfWork) : RepositoryBase(unitOfWork), IFollowUpRepository
    {
        public async Task<long> Create(FollowUp followUp)
        {
            var sql = $"""
                INSERT INTO sales_FollowUps 
                    (LeadId, AssignedTo, DueAt, Notes, CreatedAt) 
                VALUES (@leadId, @assignedTo, @dueAt, @notes, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@leadId", followUp.LeadId);
            cmd.AddParameter("@assignedTo", followUp.AssignedTo);
            cmd.AddParameter("@dueAt", followUp.DueAt);
            cmd.AddParameter("@notes", followUp.Notes);
            cmd.AddParameter("@createdAt", followUp.CreatedAt);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<FollowUp?> GetById(long id)
        {
            var sql = $"""
                SELECT Id, LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt
                FROM sales_FollowUps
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

            return ConstructFollowUp(reader);
        }

        public async Task<IReadOnlyList<FollowUp>> GetByLeadId(long leadId)
        {
            var sql = $"""
                SELECT Id, LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt
                FROM sales_FollowUps
                WHERE LeadId = @leadId
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@leadId", leadId);

            var followUps = new List<FollowUp>();
            
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                followUps.Add(ConstructFollowUp(reader));
            }

            return followUps;
        }

        public async Task<IReadOnlyList<FollowUp>> GetPendingByAssignedTo(long employeeId)
        {
            var sql = $"""
                SELECT Id, LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt
                FROM sales_FollowUps
                WHERE AssignedTo = @assignedTo AND CompletedAt IS NULL
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@assignedTo", employeeId);

            var followUps = new List<FollowUp>();
            
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                followUps.Add(ConstructFollowUp(reader));
            }

            return followUps;
        }

        public async Task Update(FollowUp followUp)
        {
            var sql = $"""
                UPDATE sales_FollowUps
                SET DueAt = @dueAt,
                    Notes = @notes
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@dueAt", followUp.DueAt);
            cmd.AddParameter("@notes", followUp.Notes);
            cmd.AddParameter("@id", followUp.Id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task MarkCompleted(long id, DateTime completedAt)
        {
            var sql = $"""
                UPDATE sales_FollowUps
                SET CompletedAt = @completedAt
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@completedAt", completedAt);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> Delete(long id)
        {
            var sql = $"""
                UPDATE sales_FollowUps 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<FollowUpComposite>> GetDueToday(long employeeId)
        {
            var sql = $"""
                       SELECT 
                        f.Id AS FollowUpId,
                        f.LeadId,
                        c.Id AS ContactId,
                        c.Name AS ContactName,
                        c.Email,
                        c.Phone,
                        co.Name AS CompanyName,
                        f.DueAt,
                        f.Notes
                       FROM sales_FollowUps f
                       INNER JOIN sales_Leads l ON f.LeadId = l.Id
                       INNER JOIN sales_Contacts c ON l.ContactId = c.Id
                       INNER JOIN operations_Companies co ON c.CompanyId = co.Id
                       WHERE f.AssignedTo = @employeeId 
                        AND f.CompletedAt IS NULL
                        AND DATE(f.DueAt) = DATE(UTC_TIMESTAMP())
                        AND f.IsDeleted = 0 
                       ORDER BY f.DueAt ASC;
                       """;
            
            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@employeeId", employeeId);
            
            var list = new List<FollowUpComposite>();
            
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new FollowUpComposite
                {
                    FollowUpId = reader.GetInt64("FollowUpId"),
                    LeadId = reader.GetInt64("LeadId"),
                    ContactId = reader.GetInt64("ContactId"),
                    ContactName = reader.GetString("ContactName"),
                    Email = reader.GetString("Email"),
                    Phone = reader.GetNullableString("Phone"),
                    CompanyName = reader.GetString("CompanyName"),
                    DueAt = reader.GetDateTime("DueAt"),
                    Notes = reader.GetNullableString("Notes")
                });
            }

            return list;
        }

        private static FollowUp ConstructFollowUp(DbDataReader reader)
        {
            return new FollowUp
            {
                Id = reader.GetInt64("Id"),
                LeadId = reader.GetInt64("LeadId"),
                AssignedTo = reader.GetInt64("AssignedTo"),
                DueAt = reader.GetDateTime("DueAt"),
                Notes = reader.IsDBNull("Notes") ? null : reader.GetString("Notes"),
                CompletedAt = reader.IsDBNull("CompletedAt") ? null : reader.GetDateTime("CompletedAt"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}
