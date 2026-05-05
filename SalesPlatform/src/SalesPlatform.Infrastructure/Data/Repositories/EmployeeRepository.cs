using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class EmployeeRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IEmployeeRepository
    {
        public async Task<long> Create(Employee employee, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO operations_Employees (
                    Name, 
                    Email, 
                    PasswordHash, 
                    CreatedAt, 
                    Role, 
                    ManagerId, 
                    CurrentProductId
                )
                VALUES (
                    @name, 
                    @email, 
                    @passwordHash, 
                    @createdAt, 
                    @role,
                    @managerId,
                    @currentProductId
                );
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@name", employee.Name);
            cmd.AddParameter("@email", employee.Email);
            cmd.AddParameter("@passwordHash", employee.PasswordHash);
            cmd.AddParameter("@createdAt", employee.CreatedAt);
            cmd.AddParameter("@role", employee.Role);
            cmd.AddParameter("@managerId", employee.ManagerId);
            cmd.AddParameter("@currentProductId", employee.CurrentProductId);

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        public async Task<Employee?> GetById(long id, CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendEmployeeSelect(sql, includePassword: false, asDto: false);
            sql.AppendLine(
                """
                WHERE e.Id = @id
                    AND e.IsActive = 1;
                """
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructEmployee(reader);
        }

        public async Task<EmployeeDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendEmployeeSelect(sql, false, true);
            sql.AppendLine(
                """
                WHERE e.Id = @id
                    AND e.IsActive = 1;
                """
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructEmployeeDto(reader);
        }

        // ========== IMPORTANT ==========
        // Exclusively use for issuing JWTs
        // Will contain the PasswordHash
        public async Task<Employee?> GetByEmailWithPassword(
            string email,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder();
            AppendEmployeeSelect(sql, includePassword: true);
            sql.AppendLine(
                """
                WHERE e.Email = @email
                    AND e.IsActive = 1;
                """
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructEmployee(reader, true);
        }

        public async Task<Employee?> GetByEmail(string email, CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendEmployeeSelect(sql);
            sql.AppendLine(
                """
                WHERE e.Email = @email
                    AND e.IsActive = 1;
                """
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructEmployee(reader);
        }

        public async Task<PagedResult<EmployeeDto>> GetAll(
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? search = null
        )
        {
            var countSql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Employees e
                WHERE e.IsActive = 1
                """
            );

            var sql = new StringBuilder();
            AppendEmployeeSelect(sql, false, true);
            sql.AppendLine(
                """
                WHERE e.IsActive = 1
                """
            );

            if (!string.IsNullOrWhiteSpace(search))
            {
                countSql.AppendLine("    AND (e.Name LIKE @search OR e.Email LIKE @search)");
                sql.AppendLine("    AND (e.Name LIKE @search OR e.Email LIKE @search)");
            }

            countSql.AppendLine(
                """
                ;
                """
            );
            sql.AppendLine(
                """
                ORDER BY e.CreatedAt DESC, e.Id DESC
                LIMIT @limit OFFSET @offset;
                """
            );

            var list = new List<EmployeeDto>();
            var offset = (page - 1) * pageSize;

            await using var countCmd = await CreateCommand(countSql.ToString(), cancellationToken);
            AddSearchParameter(countCmd, search);
            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            AddSearchParameter(cmd, search);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", offset);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructEmployeeDto(reader));
            }

            return new PagedResult<EmployeeDto>(list, page, pageSize, totalCount);
        }

        public async Task<int> Update(Employee employee, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Employees
                SET Name = @name,
                    Email = @email
                WHERE Id = @id
                    AND IsActive = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", employee.Id);
            cmd.AddParameter("@name", employee.Name);
            cmd.AddParameter("@email", employee.Email);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> Deactivate(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Employees 
                SET IsActive = 0
                WHERE Id = @id
                    AND IsActive = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<PagedResult<EmployeeDto>> GetByManagerId(
            long managerId,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? search = null
        )
        {
            var countSql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Employees e
                WHERE e.ManagerId = @managerId
                    AND e.IsActive = 1
                """
            );

            var sql = new StringBuilder();
            AppendEmployeeSelect(sql, false, true);
            sql.AppendLine(
                """
                WHERE e.ManagerId = @managerId
                    AND e.IsActive = 1
                """
            );

            if (!string.IsNullOrWhiteSpace(search))
            {
                countSql.AppendLine("    AND (e.Name LIKE @search OR e.Email LIKE @search)");
                sql.AppendLine("    AND (e.Name LIKE @search OR e.Email LIKE @search)");
            }

            countSql.AppendLine(
                """
                ;
                """
            );
            sql.AppendLine(
                """
                ORDER BY e.CreatedAt DESC, e.Id DESC
                LIMIT @limit OFFSET @offset;
                """
            );

            var list = new List<EmployeeDto>();
            var offset = (page - 1) * pageSize;

            await using var countCmd = await CreateCommand(countSql.ToString(), cancellationToken);
            countCmd.AddParameter("@managerId", managerId);
            AddSearchParameter(countCmd, search);
            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@managerId", managerId);
            AddSearchParameter(cmd, search);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", offset);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructEmployeeDto(reader));
            }

            return new PagedResult<EmployeeDto>(list, page, pageSize, totalCount);
        }

        public async Task<bool> IsManagedBy(
            long salesRepId,
            long managerId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM operations_Employees
                    WHERE Id = @salesRepId
                        AND ManagerId = @managerId
                        AND IsActive = 1
                );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@managerId", managerId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        public async Task<IReadOnlyList<long>> GetManagedSalesRepIds(
            long managerId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                SELECT Id
                FROM operations_Employees
                WHERE ManagerId = @managerId
                    AND IsActive = 1;
                """;

            var results = new List<long>();

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@managerId", managerId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(reader.GetInt64("Id"));
            }

            return results;
        }

        public async Task<int> AssignManager(
            long salesRepId,
            long managerId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE operations_Employees
                SET ManagerId = @managerId
                WHERE Id = @salesRepId
                 AND IsActive = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@managerId", managerId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> AssignProduct(
            long salesRepId,
            long productId,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE operations_Employees
                SET CurrentProductId = @productId
                WHERE Id = @salesRepId
                 AND IsActive = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@productId", productId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> CountAssignedToProduct(
            long productId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT COUNT(*)
                FROM operations_Employees
                WHERE CurrentProductId = @productId
                    AND IsActive = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@productId", productId);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<int> ReassignManager(
            long fromManagerId,
            long toManagerId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                    UPDATE operations_Employees
                    SET ManagerId = @toManagerId
                    WHERE ManagerId = @fromManagerId
                      AND IsActive = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@fromManagerId", fromManagerId);
            cmd.AddParameter("@toManagerId", toManagerId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void AddSearchParameter(DbCommand command, string? search)
        {
            if (!string.IsNullOrWhiteSpace(search))
            {
                command.AddParameter("@search", $"%{search.Trim()}%");
            }
        }

        private static Employee ConstructEmployee(DbDataReader reader, bool withPassword = false)
        {
            return new Employee
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Email = reader.GetString("Email"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                Role = (EmployeeRole)reader.GetInt16("Role"),
                PasswordHash = withPassword ? reader.GetString("PasswordHash") : string.Empty,
                CurrentProductId = reader.GetNullableInt64("CurrentProductId"),
                ManagerId = reader.GetNullableInt64("ManagerId"),
            };
        }

        private static EmployeeDto ConstructEmployeeDto(DbDataReader reader)
        {
            return new EmployeeDto
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Email = reader.GetString("Email"),
                Role = (EmployeeRole)reader.GetInt16("Role"),
                ManagerId = reader.GetNullableInt64("ManagerId"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                ManagerName = reader.GetNullableString("ManagerName") ?? string.Empty,
                CurrentProductName = reader.GetNullableString("CurrentProductName") ?? string.Empty,
            };
        }

        private static void AppendEmployeeSelect(
            StringBuilder sb,
            bool includePassword = false,
            bool asDto = false
        )
        {
            sb.AppendLine(
                """
                SELECT 
                    e.Id,
                    e.Name,
                    e.Role,
                    e.Email,
                    e.CreatedAt,
                    e.ManagerId
                """
            );

            if (includePassword)
            {
                sb.AppendLine(", e.PasswordHash");
            }

            sb.AppendLine(
                asDto
                    ? """
                    , p.Name AS CurrentProductName,
                      m.Name AS ManagerName
                    """
                    : """
                    , e.CurrentProductId,
                      e.ManagerId
                    """
            );

            sb.AppendLine(
                """
                FROM operations_Employees e
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    LEFT JOIN operations_Products p ON e.CurrentProductId = p.Id
                    LEFT JOIN operations_Employees m ON e.ManagerId = m.Id
                    """
                );
            }
        }
    }
}
