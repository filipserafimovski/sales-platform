using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class EmployeeRepository(IUnitOfWork unitOfWork) : RepositoryBase(unitOfWork), IEmployeeRepository
    {
        public async Task<long> Create(Employee employee)
        {
            var sql = $"""
                INSERT INTO operations_Employees (Name, Email, PasswordHash, CreatedAt, Role)
                VALUES (@name, @email, @passwordHash, @createdAt, @role);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@name", employee.Name);
            cmd.AddParameter("@email", employee.Email);
            cmd.AddParameter("@passwordHash", employee.PasswordHash);
            cmd.AddParameter("@createdAt", employee.CreatedAt);
            cmd.AddParameter("@role", employee.Role);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<Employee?> GetById(long id)
        {
            var sql = $"""
                SELECT Id, Name, Role, Email, CreatedAt, CurrentProductId, ManagerId
                FROM operations_Employees
                WHERE Id = @id
                    AND IsActive = 1;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructEmployee(reader);
        }

        // ========== IMPORTANT ==========
        // Exclusively use for issuing JWTs
        // Will contain the PasswordHash
        public async Task<Employee?> GetByEmail(string email)
        {
            var sql = $"""
                       SELECT Id, Name, Role, Email, PasswordHash, CreatedAt, ManagerId, CurrentProductId
                       FROM operations_Employees
                       WHERE Email = @email
                        AND IsActive = 1;
                       """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@email", email);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructEmployee(reader, true);
        }

        public async Task<IReadOnlyList<Employee>> GetAll()
        {
            var sql = $"""
                SELECT Id, Name, Role, Email, CreatedAt, CurrentProductId, ManagerId
                FROM operations_Employees
                WHERE IsActive = 1;
                """;

            var list = new List<Employee>();

            await using var cmd = CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(ConstructEmployee(reader));
            }

            return list;
        }

        public async Task<int> Update(Employee employee)
        {
            var sql = $"""
                UPDATE operations_Employees
                SET Name = @name,
                    Email = @email
                WHERE Id = @id
                    AND IsActive = 1;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", employee.Id);
            cmd.AddParameter("@name", employee.Name);
            cmd.AddParameter("@email", employee.Email);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> Deactivate(long id)
        {
            var sql = $"""
                UPDATE operations_Employees 
                SET IsActive = 0
                WHERE Id = @id
                    AND IsActive = 1;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<Employee>> GetByManagerId(long managerId)
        {
            var sql = $"""
                SELECT Id, Name, Role, Email, CreatedAt
                FROM operations_Employees
                WHERE ManagerId = @managerId
                    AND IsActive = 1;
                """;

            var list = new List<Employee>();

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@managerId", managerId);

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(ConstructEmployee(reader));
            }

            return list;
        }

        public async Task<bool> IsManagedBy(long salesRepId, long managerId)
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

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@managerId", managerId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        public async Task<IReadOnlyList<long>> GetManagedSalesRepIds(long managerId)
        {
            var sql = $"""
                SELECT Id
                FROM operations_Employees
                WHERE ManagerId = @managerId
                    AND IsActive = 1;
                """;

            var results = new List<long>();

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@managerId", managerId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while(await reader.ReadAsync())
            {
                results.Add(reader.GetInt64("Id"));
            }

            return results;
        }

        public async Task<int> AssignManager(long salesRepId, long managerId)
        {
            var sql = $"""
                       UPDATE operations_Employees
                       SET ManagerId = @managerId
                       WHERE Id = @salesRepId
                        AND IsActive = 1;
                       """;
            
            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@managerId", managerId);
            
            return await cmd.ExecuteNonQueryAsync();
        }
        
        public async Task<int> AssignProduct(long salesRepId, long productId)
        {
            var sql = $"""
                       UPDATE operations_Employees
                       SET CurrentProductId = @productId
                       WHERE Id = @salesRepId
                        AND IsActive = 1;
                       """;
            
            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@productId", productId);
            
            return await cmd.ExecuteNonQueryAsync();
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
                PasswordHash = withPassword
                ? reader.GetString("PasswordHash")
                : string.Empty,
                CurrentProductId = reader.GetNullableInt64("CurrentProductId"),
                ManagerId = reader.GetNullableInt64("ManagerId"),
            };
        }
    }
}
