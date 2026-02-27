using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class FollowUpRepository(DbConnectionFactory dbConnectionFactory) : IFollowUpRepository
    {
        private readonly DbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

        public async Task<long> Create(FollowUp followUp)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                INSERT INTO sales_FollowUps 
                    (LeadId, AssignedTo, DueAt, Notes, CreatedAt) 
                VALUES (@leadId, @assignedTo, @dueAt, @notes, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt
                FROM sales_FollowUps
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt
                FROM sales_FollowUps
                WHERE LeadId = @leadId;
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt
                FROM sales_FollowUps
                WHERE AssignedTo = @assignedTo AND CompletedAt IS NULL;
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                UPDATE sales_FollowUps
                SET DueAt = @dueAt,
                    Notes = @notes
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@dueAt", followUp.DueAt);
            cmd.AddParameter("@notes", followUp.Notes);
            cmd.AddParameter("@id", followUp.Id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task MarkCompleted(long id, DateTime completedAt)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                UPDATE sales_FollowUps
                SET CompletedAt = @completedAt
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@completedAt", completedAt);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task Delete(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                DELETE FROM sales_FollowUps 
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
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
