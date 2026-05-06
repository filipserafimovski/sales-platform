using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.FollowUps.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class FollowUpRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IFollowUpRepository
    {
        public async Task<long> Create(FollowUp followUp, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO sales_FollowUps 
                    (LeadId, AssignedTo, DueAt, Notes, CompletedAt, CreatedAt) 
                VALUES (@leadId, @assignedTo, @dueAt, @notes, @completedAt, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", followUp.LeadId);
            cmd.AddParameter("@assignedTo", followUp.AssignedTo);
            cmd.AddParameter("@dueAt", followUp.DueAt);
            cmd.AddParameter("@notes", followUp.Notes);
            cmd.AddParameter("@completedAt", followUp.CompletedAt);
            cmd.AddParameter("@createdAt", followUp.CreatedAt);

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        public async Task<FollowUpDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();

            AppendFollowUpSelect(sb, true);
            sb.AppendLine(
                """
                WHERE f.Id = @id
                AND f.IsDeleted = 0;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructFollowUpDto(reader);
        }

        public async Task<FollowUp?> GetById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();

            AppendFollowUpSelect(sb);
            sb.AppendLine(
                """
                WHERE f.Id = @id
                AND f.IsDeleted = 0;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructFollowUp(reader);
        }

        public async Task<PagedResult<FollowUpDto>> GetByLeadId(
            long leadId,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        )
        {
            var countSql = """
                SELECT COUNT(*)
                FROM sales_FollowUps f
                WHERE f.LeadId = @leadId
                    AND f.IsDeleted = 0;
                """;

            var sb = new StringBuilder();

            AppendFollowUpSelect(sb, true);
            sb.AppendLine(
                """
                WHERE f.LeadId = @leadId
                 AND f.IsDeleted = 0;
                ORDER BY f.DueAt ASC, f.Id ASC
                LIMIT @limit OFFSET @offset;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@leadId", leadId);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            await using var countCmd = await CreateCommand(countSql, cancellationToken);
            countCmd.AddParameter("@leadId", leadId);
            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            var list = new List<FollowUpDto>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructFollowUpDto(reader));
            }

            return new PagedResult<FollowUpDto>(list, page, pageSize, totalCount);
        }

        public async Task<PagedResult<FollowUpDto>> GetPendingByAssignedTo(
            long employeeId,
            int page,
            int pageSize,
            DateTime? excludeFrom,
            DateTime? excludeTo,
            CancellationToken cancellationToken
        )
        {
            var countSql = new StringBuilder(
                $"""
                SELECT COUNT(*)
                FROM sales_FollowUps f
                INNER JOIN sales_Leads l ON f.LeadId = l.Id
                WHERE f.AssignedTo = @assignedTo
                    AND f.CompletedAt IS NULL
                    AND f.IsDeleted = 0
                    AND l.Status NOT IN ({(int)LeadStatus.Lost}, {(int)LeadStatus.Won})
                """
            );

            var sb = new StringBuilder();

            AppendFollowUpSelect(sb, true);
            sb.AppendLine(
                $"""
                WHERE f.AssignedTo = @assignedTo
                 AND f.CompletedAt IS NULL
                 AND f.IsDeleted = 0
                 AND l.Status NOT IN ({(int)LeadStatus.Lost}, {(int)LeadStatus.Won})
                """
            );

            if (excludeFrom.HasValue && excludeTo.HasValue)
            {
                sb.AppendLine(" AND (f.DueAt < @excludeFrom OR f.DueAt >= @excludeTo)");
                countSql.AppendLine(" AND (f.DueAt < @excludeFrom OR f.DueAt >= @excludeTo)");
            }

            sb.AppendLine(
                """
                ORDER BY f.DueAt ASC, f.Id ASC
                LIMIT @limit OFFSET @offset;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@assignedTo", employeeId);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            await using var countCmd = await CreateCommand(countSql.ToString(), cancellationToken);
            countCmd.AddParameter("@assignedTo", employeeId);

            if (excludeFrom.HasValue && excludeTo.HasValue)
            {
                cmd.AddParameter("@excludeFrom", excludeFrom.Value);
                cmd.AddParameter("@excludeTo", excludeTo.Value);
                countCmd.AddParameter("@excludeFrom", excludeFrom.Value);
                countCmd.AddParameter("@excludeTo", excludeTo.Value);
            }

            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            var list = new List<FollowUpDto>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructFollowUpDto(reader));
            }

            return new PagedResult<FollowUpDto>(list, page, pageSize, totalCount);
        }

        public async Task Update(FollowUp followUp, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE sales_FollowUps
                SET DueAt = @dueAt,
                    Notes = @notes
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@dueAt", followUp.DueAt);
            cmd.AddParameter("@notes", followUp.Notes);
            cmd.AddParameter("@id", followUp.Id);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task MarkCompleted(
            long id,
            DateTime completedAt,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE sales_FollowUps
                SET CompletedAt = @completedAt
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@completedAt", completedAt);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> SoftDelete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE sales_FollowUps 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> SoftDeleteByLeadId(long leadId, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE sales_FollowUps
                SET IsDeleted = 1
                WHERE LeadId = @leadId
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", leadId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDeleteByLeadId(long leadId, CancellationToken cancellationToken)
        {
            var sql = """
                DELETE
                FROM sales_FollowUps
                WHERE LeadId = @leadId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", leadId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<PagedResult<FollowUpDto>> GetDueBetween(
            long employeeId,
            DateTime from,
            DateTime to,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        )
        {
            return await GetDueBetweenForEmployee(
                employeeId,
                from,
                to,
                page,
                pageSize,
                cancellationToken
            );
        }

        public async Task<PagedResult<FollowUpDto>> GetDueBetweenForEmployee(
            long employeeId,
            DateTime from,
            DateTime to,
            int page,
            int pageSize,
            CancellationToken cancellationToken
        )
        {
            var countSql = $"""
                SELECT COUNT(*)
                FROM sales_FollowUps f
                INNER JOIN sales_Leads l ON f.LeadId = l.Id
                WHERE f.AssignedTo = @employeeId
                   AND f.CompletedAt IS NULL
                   AND f.DueAt >= @from
                   AND f.DueAt < @to
                   AND f.IsDeleted = 0
                   AND l.Status NOT IN ({(int)LeadStatus.Lost}, {(int)LeadStatus.Won});
                """;

            var sb = new StringBuilder();
            AppendFollowUpSelect(sb, true);
            sb.Append(
                $"""
                WHERE f.AssignedTo = @employeeId
                   AND f.CompletedAt IS NULL
                   AND f.DueAt >= @from
                   AND f.DueAt < @to
                   AND f.IsDeleted = 0
                   AND l.Status NOT IN ({(int)LeadStatus.Lost}, {(int)LeadStatus.Won})
                ORDER BY f.DueAt ASC, f.Id ASC
                LIMIT @limit OFFSET @offset;
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@employeeId", employeeId);
            cmd.AddParameter("@from", from);
            cmd.AddParameter("@to", to);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            await using var countCmd = await CreateCommand(countSql, cancellationToken);
            countCmd.AddParameter("@employeeId", employeeId);
            countCmd.AddParameter("@from", from);
            countCmd.AddParameter("@to", to);
            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            var list = new List<FollowUpDto>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructFollowUpDto(reader));
            }

            return new PagedResult<FollowUpDto>(list, page, pageSize, totalCount);
        }

        private static void AppendFollowUpSelect(StringBuilder sb, bool asDto = false)
        {
            sb.AppendLine(
                """
                SELECT 
                    f.Id,
                    f.LeadId,
                    f.AssignedTo,
                    f.DueAt,
                    f.Notes,
                    f.CompletedAt,
                    f.CreatedAt
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    , con.Id AS ContactId,
                      con.Name AS ContactName,
                      con.Email,
                      con.Phone,
                      com.Name AS CompanyName,
                      l.SalesRepId AS LeadOwnerId,
                      owner.Name AS LeadOwnerName
                    """
                );
            }

            sb.AppendLine(
                """
                FROM sales_FollowUps f
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    INNER JOIN sales_Leads l ON f.LeadId = l.Id
                    INNER JOIN sales_Contacts con ON l.ContactId = con.Id
                    INNER JOIN operations_Companies com ON con.CompanyId = com.Id
                    INNER JOIN operations_Employees owner ON owner.Id = l.SalesRepId
                    """
                );
            }
        }

        private static FollowUp ConstructFollowUp(DbDataReader reader)
        {
            return new FollowUp
            {
                Id = reader.GetInt64("Id"),
                LeadId = reader.GetInt64("LeadId"),
                AssignedTo = reader.GetInt64("AssignedTo"),
                DueAt = reader.GetDateTime("DueAt"),
                Notes = reader.GetNullableString("Notes"),
                CompletedAt = reader.GetNullableDateTime("CompletedAt"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }

        private static FollowUpDto ConstructFollowUpDto(DbDataReader reader)
        {
            return new FollowUpDto
            {
                Id = reader.GetInt64("Id"),
                LeadId = reader.GetInt64("LeadId"),
                AssignedTo = reader.GetInt64("AssignedTo"),
                ContactName = reader.GetString("ContactName"),
                Email = reader.GetString("Email"),
                Phone = reader.GetNullableString("Phone"),
                CompanyName = reader.GetString("CompanyName"),
                LeadOwnerId = reader.GetInt64("LeadOwnerId"),
                LeadOwnerName = reader.GetString("LeadOwnerName"),
                DueAt = reader.GetDateTime("DueAt"),
                Notes = reader.GetNullableString("Notes"),
                CompletedAt = reader.GetNullableDateTime("CompletedAt"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }
    }
}
