using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class EmployeeRepository(IDbConnectionFactory dbConnectionFactory) : IEmployeeRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory = dbConnectionFactory;

        public async Task<long> Create(Employee employee)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                INSERT INTO operations_Employees (Name, Email, CreatedAt, Role)
                VALUES (@name, @email, @createdAt, @role);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@name", employee.Name);
            cmd.AddParameter("@email", employee.Email);
            cmd.AddParameter("@createdAt", employee.CreatedAt);
            cmd.AddParameter("@role", employee.Role);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result);
        }

        public async Task<Employee?> GetById(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, Name, Role, Email, CreatedAt
                FROM operations_Employees
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructEmployee(reader);
        }

        public async Task<IReadOnlyList<Employee>> GetAll()
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, Name, Role, Email, CreatedAt
                FROM operations_Employees;
                """;

            var list = new List<Employee>();

            await using var cmd = db.CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                list.Add(ConstructEmployee(reader));
            }

            return list;
        }

        public async Task Update(Employee employee)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                UPDATE operations_Employees
                SET Name = @name,
                    Email = @email
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", employee.Id);
            cmd.AddParameter("@name", employee.Name);
            cmd.AddParameter("@email", employee.Email);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task Delete(long id)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                DELETE FROM operations_Employees 
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<Employee>> GetByManagerId(long managerId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, Name, Role, Email, CreatedAt
                FROM operations_Employees
                WHERE ManagerId = @managerId;
                """;

            var list = new List<Employee>();

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM operations_Employees
                    WHERE Id = @salesRepId
                        AND ManagerId = @managerId
                );
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id
                FROM operations_Employees
                WHERE ManagerId = @managerId;
                """;

            var results = new List<long>();

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@managerId", managerId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while(await reader.ReadAsync())
            {
                results.Add(reader.GetInt64("Id"));
            }

            return results;
        }

        public async Task AssignManager(long salesRepId, long managerId)
        {
            await using var db = await _dbConnectionFactory.OpenConnectionAsync();

            var sql = $"""
                       UPDATE operations_Employees
                       SET ManagerId = @managerId
                       WHERE Id = @salesRepId;
                       """;
            
            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@salesRepId", salesRepId);
            cmd.AddParameter("@managerId", managerId);
            
            var rowsAffected = await cmd.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                throw new InvalidOperationException($"Employee {salesRepId} was not found.");
            }
        }

        private static Employee ConstructEmployee(DbDataReader reader)
        {
            return new Employee
            {
                Id = reader.GetInt64("Id"),
                Name = reader.GetString("Name"),
                Email = reader.GetString("Email"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                Role = (EmployeeRole)reader.GetInt16("Role")
            };
        }
    }
}
