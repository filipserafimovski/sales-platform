using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class EmployeeRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IEmployeeRepository
    {
        private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
            string,
            string
        >(StringComparer.OrdinalIgnoreCase)
        {
            ["Name"] = "e.Name",
            ["CreatedAt"] = "e.CreatedAt",
        };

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

        public async Task<Employee?> GetInactiveById(long id, CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendEmployeeSelect(sql, includePassword: false, asDto: false);
            sql.AppendLine(
                """
                WHERE e.Id = @id
                    AND e.IsActive = 0;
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
            string? search = null,
            bool inactiveOnly = false,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc,
            EmployeeRole? role = null
        )
        {
            var isActive = !inactiveOnly;
            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sql = new StringBuilder();

            AppendEmployeeSelect(sql, false, true);

            sql.AppendLine("WHERE e.IsActive = @isActive");

            AppendEmployeeRolePredicate(sql);
            AppendEmployeeSearchPredicate(sql);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "e.CreatedAt DESC, e.Id DESC",
                "e.Id DESC"
            );
            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var list = new List<EmployeeDto>();
            var offset = (page - 1) * pageSize;

            var totalCount = await CountEmployees(
                isActive,
                normalizedSearch,
                role,
                cancellationToken
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@isActive", isActive);
            cmd.AddParameter("@role", role.HasValue ? (int)role.Value : DBNull.Value);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", offset);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructEmployeeDto(reader));
            }

            return new PagedResult<EmployeeDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountEmployees(
            bool isActive,
            string? normalizedSearch,
            EmployeeRole? role,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Employees e
                WHERE e.IsActive = @isActive
                """
            );

            AppendEmployeeRolePredicate(sql);
            AppendEmployeeSearchPredicate(sql);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@isActive", isActive);
            cmd.AddParameter("@role", role.HasValue ? (int)role.Value : DBNull.Value);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        private static void AppendEmployeeRolePredicate(StringBuilder sql)
        {
            sql.AppendLine();
            sql.AppendLine("AND (@role IS NULL OR e.Role = @role)");
        }

        private static void AppendEmployeeSearchPredicate(StringBuilder sql)
        {
            sql.AppendLine();
            sql.AppendLine(
                """
                AND (
                    @search IS NULL
                    OR e.Name LIKE @search
                    OR e.Email LIKE @search
                )
                """
            );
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

        public async Task<int> Reactivate(long id, CancellationToken cancellationToken)
        {
            var sql = """
                UPDATE operations_Employees
                SET IsActive = 1
                WHERE Id = @id
                    AND IsActive = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDelete(long id, CancellationToken cancellationToken)
        {
            var sql = """
                DELETE
                FROM operations_Employees
                WHERE Id = @id
                    AND IsActive = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<EmployeeHardDeleteResult> HardDeleteOperationalReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var noCallListEntries = await HardDeleteNoCallListReferences(id, cancellationToken);
            var activityReports = await HardDeleteActivityReportReferences(id, cancellationToken);
            var leaderboardRows = await HardDeleteLeaderboardReferences(id, cancellationToken);
            var overseenOrdersDetached = await DetachOverseenOrders(id, cancellationToken);
            var orderItems = await HardDeleteOrderItemReferences(id, cancellationToken);
            var orders = await HardDeleteOrderReferences(id, cancellationToken);
            var followUps = await HardDeleteFollowUpReferences(id, cancellationToken);
            var leads = await HardDeleteLeadReferences(id, cancellationToken);
            var contacts = await HardDeleteContactReferences(id, cancellationToken);

            return new EmployeeHardDeleteResult(
                noCallListEntries,
                activityReports,
                leaderboardRows,
                overseenOrdersDetached,
                orderItems,
                orders,
                followUps,
                leads,
                contacts
            );
        }

        private async Task<int> HardDeleteNoCallListReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE ncl
                FROM sales_NoCallList ncl
                LEFT JOIN sales_Contacts con ON con.Id = ncl.ContactId
                WHERE ncl.CreatedBy = @id
                    OR con.CreatedBy = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteActivityReportReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE
                FROM analytics_ActivityReports
                WHERE EmployeeId = @id
                    OR RequestedBy = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteLeaderboardReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE
                FROM analytics_Leaderboard
                WHERE EmployeeId = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> DetachOverseenOrders(long id, CancellationToken cancellationToken)
        {
            var sql = """
                UPDATE operations_Orders
                SET OverseenByManagerId = NULL
                WHERE OverseenByManagerId = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteOrderItemReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE oi
                FROM operations_OrderItems oi
                INNER JOIN operations_Orders o ON o.Id = oi.OrderId
                WHERE o.SalesRepId = @id
                    OR o.LeadId IN (
                        SELECT l.Id
                        FROM sales_Leads l
                        LEFT JOIN sales_Contacts con ON con.Id = l.ContactId
                        WHERE l.SalesRepId = @id
                            OR con.CreatedBy = @id
                    );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteOrderReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE o
                FROM operations_Orders o
                WHERE o.SalesRepId = @id
                    OR o.LeadId IN (
                        SELECT l.Id
                        FROM sales_Leads l
                        LEFT JOIN sales_Contacts con ON con.Id = l.ContactId
                        WHERE l.SalesRepId = @id
                            OR con.CreatedBy = @id
                    );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteFollowUpReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE f
                FROM sales_FollowUps f
                LEFT JOIN sales_Leads l ON l.Id = f.LeadId
                LEFT JOIN sales_Contacts con ON con.Id = l.ContactId
                WHERE f.AssignedTo = @id
                    OR l.SalesRepId = @id
                    OR con.CreatedBy = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteLeadReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE l
                FROM sales_Leads l
                LEFT JOIN sales_Contacts con ON con.Id = l.ContactId
                WHERE l.SalesRepId = @id
                    OR con.CreatedBy = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<int> HardDeleteContactReferences(
            long id,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE
                FROM sales_Contacts
                WHERE CreatedBy = @id;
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
            string? search = null,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sql = new StringBuilder();

            AppendEmployeeSelect(sql, false, true);

            sql.AppendLine(
                """
                WHERE e.ManagerId = @managerId
                    AND e.IsActive = 1
                """
            );

            AppendEmployeeSearchPredicate(sql);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "e.CreatedAt DESC, e.Id DESC",
                "e.Id DESC"
            );

            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var list = new List<EmployeeDto>();
            var offset = (page - 1) * pageSize;

            var totalCount = await CountManagedEmployees(
                managerId,
                normalizedSearch,
                cancellationToken
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@managerId", managerId);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", offset);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructEmployeeDto(reader));
            }

            return new PagedResult<EmployeeDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountManagedEmployees(
            long managerId,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Employees e
                WHERE e.ManagerId = @managerId
                    AND e.IsActive = 1
                """
            );
            AppendEmployeeSearchPredicate(sql);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@managerId", managerId);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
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

        public async Task<int> CountAssignedEmployees(
            long managerId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT COUNT(*)
                FROM operations_Employees
                WHERE ManagerId = @managerId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@managerId", managerId);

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
                CurrentProductId = reader.GetNullableInt64("CurrentProductId"),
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
                    , e.CurrentProductId,
                      p.Name AS CurrentProductName,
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
