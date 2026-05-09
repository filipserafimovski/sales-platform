using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IOrderRepository
    {
        private static readonly IReadOnlyDictionary<string, string> SortColumns = new Dictionary<
            string,
            string
        >(StringComparer.OrdinalIgnoreCase)
        {
            ["OrderId"] = "o.Id",
            ["CreatedAt"] = "o.CreatedAt",
            ["TotalAmount"] = "o.TotalAmount",
        };

        public async Task<long> Create(Order order, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO operations_Orders
                    (LeadId, SalesRepId, OverseenByManagerId, TotalAmount, IsLocked, CreatedAt)
                VALUES
                    (@leadId, @salesRepId, @overseenByManagerId, @totalAmount, @isLocked, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", order.LeadId);
            cmd.AddParameter("@salesRepId", order.SalesRepId);
            cmd.AddParameter("@overseenByManagerId", order.OverseenByManagerId);
            cmd.AddParameter("@totalAmount", order.TotalAmount);
            cmd.AddParameter("@isLocked", order.IsLocked);
            cmd.AddParameter("@createdAt", order.CreatedAt);

            return Convert.ToInt64(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<PagedResult<OrderDto>> GetAll(
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            bool deletedOnly = false,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sql = new StringBuilder();

            AppendOrderSelect(sql, asDto: true);

            sql.AppendLine("WHERE o.IsDeleted = @deletedOnly");

            AppendOrderSearchPredicate(sql);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "o.CreatedAt DESC, o.Id DESC",
                "o.Id DESC"
            );
            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var orders = new List<OrderDto>();
            var offset = (page - 1) * pageSize;
            var totalCount = await CountOrders(deletedOnly, normalizedSearch, cancellationToken);

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", offset);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                orders.Add(ConstructOrderDto(reader));
            }

            return new PagedResult<OrderDto>(orders, page, pageSize, totalCount);
        }

        private async Task<int> CountOrders(
            bool deletedOnly,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Orders o
                JOIN sales_Leads l ON o.LeadId = l.Id
                JOIN sales_Contacts c ON l.ContactId = c.Id
                JOIN operations_Employees e ON o.SalesRepId = e.Id
                WHERE o.IsDeleted = @deletedOnly
                """
            );
            AppendOrderSearchPredicate(sql);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@deletedOnly", deletedOnly);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        private static void AppendOrderSearchPredicate(StringBuilder sql)
        {
            sql.AppendLine();
            sql.AppendLine(
                """
                    AND (
                        @search IS NULL
                        OR CAST(o.Id AS CHAR) LIKE @search
                        OR c.Name LIKE @search
                        OR c.Email LIKE @search
                        OR e.Name LIKE @search
                    )
                """
            );
        }

        public async Task<Order?> GetById(
            long id,
            CancellationToken cancellationToken,
            bool deletedOnly = false
        )
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql);
            sql.AppendLine(
                """
                WHERE o.Id = @id
                    AND o.IsDeleted = @deletedOnly;
                """
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);
            cmd.AddParameter("@deletedOnly", deletedOnly);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructOrder(reader);
        }

        public async Task<OrderDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql, asDto: true);
            sql.AppendLine(
                """
                WHERE o.Id = @id
                    AND o.IsDeleted = 0;
                """
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructOrderDto(reader);
        }

        public async Task<PagedResult<OrderDto>> GetByCompanyId(
            long companyId,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var sql = new StringBuilder();

            AppendOrderSelect(sql, asDto: true);

            sql.AppendLine(
                """
                WHERE c.CompanyId = @companyId
                    AND o.IsDeleted = 0
                """
            );

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "o.CreatedAt DESC, o.Id DESC",
                "o.Id DESC"
            );
            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var list = new List<OrderDto>();
            var totalCount = await CountOrdersByCompany(companyId, cancellationToken);

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@companyId", companyId);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructOrderDto(reader));
            }

            return new PagedResult<OrderDto>(list, page, pageSize, totalCount);
        }

        private async Task<int> CountOrdersByCompany(
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT COUNT(*)
                FROM operations_Orders o
                JOIN sales_Leads l ON o.LeadId = l.Id
                JOIN sales_Contacts c ON l.ContactId = c.Id
                WHERE c.CompanyId = @companyId
                    AND o.IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@companyId", companyId);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<int> SoftDelete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Orders 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> Restore(long id, CancellationToken cancellationToken)
        {
            var sql = """
                UPDATE operations_Orders
                SET IsDeleted = 0
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDelete(long id, CancellationToken cancellationToken)
        {
            var sql = """
                DELETE
                FROM operations_Orders
                WHERE Id = @id
                    AND IsDeleted = 1;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> SoftDeleteByLeadId(long leadId, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Orders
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
                FROM operations_Orders
                WHERE LeadId = @leadId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", leadId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<PagedResult<OrderDto>> GetBySalesReps(
            IReadOnlyList<long> salesRepIds,
            int page,
            int pageSize,
            string? search,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            if (salesRepIds.Count == 0)
            {
                return new PagedResult<OrderDto>([], page, pageSize, 0);
            }

            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

            var sql = new StringBuilder();

            AppendOrderSelect(sql, asDto: true);

            sql.AppendLine(
                """
                WHERE o.SalesRepId IN (salesRepIds)
                    AND o.IsDeleted = 0
                """
            );

            AppendOrderSearchPredicate(sql);

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "o.CreatedAt DESC, o.Id DESC",
                "o.Id DESC"
            );
            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var totalCount = await CountOrdersBySalesReps(
                salesRepIds,
                normalizedSearch,
                cancellationToken
            );

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddInParameters("salesRepId", salesRepIds, out var inClause);
            cmd.CommandText = cmd.CommandText.Replace("salesRepIds", inClause);
            cmd.AddParameter("@search", normalizedSearch);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var results = new List<OrderDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(ConstructOrderDto(reader));
            }

            return new PagedResult<OrderDto>(results, page, pageSize, totalCount);
        }

        private async Task<int> CountOrdersBySalesReps(
            IReadOnlyList<long> salesRepIds,
            string? normalizedSearch,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder(
                """
                SELECT COUNT(*)
                FROM operations_Orders o
                JOIN sales_Leads l ON o.LeadId = l.Id
                JOIN sales_Contacts c ON l.ContactId = c.Id
                JOIN operations_Employees e ON o.SalesRepId = e.Id
                WHERE o.SalesRepId IN (salesRepIds)
                    AND o.IsDeleted = 0
                """
            );

            AppendOrderSearchPredicate(sql);
            sql.AppendLine(";");

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddInParameters("salesRepId", salesRepIds, out var inClause);
            cmd.CommandText = cmd.CommandText.Replace("salesRepIds", inClause);
            cmd.AddParameter("@search", normalizedSearch);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<PagedResult<OrderDto>> GetByLeadId(
            long leadId,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? sortBy = null,
            SortDirection sortDirection = SortDirection.Desc
        )
        {
            var sql = new StringBuilder();

            AppendOrderSelect(sql, asDto: true);

            sql.AppendLine(
                """
                WHERE o.LeadId = @leadId
                    AND o.IsDeleted = 0
                """
            );

            var orderBy = SqlSortBuilder.Build(
                sortBy,
                sortDirection,
                SortColumns,
                "o.CreatedAt DESC, o.Id DESC",
                "o.Id DESC"
            );
            sql.AppendLine($"ORDER BY {orderBy}");

            sql.AppendLine("LIMIT @limit OFFSET @offset;");

            var totalCount = await CountOrdersByLead(leadId, cancellationToken);

            await using var cmd = await CreateCommand(sql.ToString(), cancellationToken);
            cmd.AddParameter("@leadId", leadId);
            cmd.AddParameter("@limit", pageSize);
            cmd.AddParameter("@offset", (page - 1) * pageSize);

            var results = new List<OrderDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(ConstructOrderDto(reader));
            }

            return new PagedResult<OrderDto>(results, page, pageSize, totalCount);
        }

        private async Task<int> CountOrdersByLead(long leadId, CancellationToken cancellationToken)
        {
            var sql = """
                SELECT COUNT(*)
                FROM operations_Orders o
                WHERE o.LeadId = @leadId
                    AND o.IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", leadId);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<int> UpdateTotalAmount(
            long orderId,
            decimal totalAmount,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE operations_Orders
                SET TotalAmount = @totalAmount
                WHERE Id = @orderId
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@totalAmount", totalAmount);
            cmd.AddParameter("@orderId", orderId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<bool> ExistsForLead(long leadId, CancellationToken cancellationToken)
        {
            var sql = $"""
                SELECT EXISTS (
                    SELECT 1
                    FROM operations_Orders
                    WHERE LeadId = @leadId
                        AND IsDeleted = 0
                );
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", leadId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        public async Task<int> UpdateLockState(
            long orderId,
            bool isLocked,
            CancellationToken cancellationToken
        )
        {
            var sql = $"""
                UPDATE operations_Orders
                SET IsLocked = @isLocked
                WHERE Id = @orderId
                    AND IsDeleted = 0;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@isLocked", isLocked);
            cmd.AddParameter("@orderId", orderId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void AppendOrderSelect(StringBuilder sb, bool asDto = false)
        {
            sb.AppendLine(
                """
                SELECT
                    o.Id,
                    o.LeadId,
                    o.SalesRepId,
                    o.OverseenByManagerId,
                    o.TotalAmount,
                    o.IsLocked,
                    o.CreatedAt
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    , c.Name AS LeadName,
                      c.Email AS LeadEmail,
                      e.Name AS SalesRepName
                    """
                );
            }

            sb.AppendLine(
                """
                FROM operations_Orders o
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    JOIN sales_Leads l ON o.LeadId = l.Id
                    JOIN sales_Contacts c ON l.ContactId = c.Id
                    JOIN operations_Employees e ON o.SalesRepId = e.Id
                    """
                );
            }
        }

        private static Order ConstructOrder(DbDataReader reader)
        {
            return new Order
            {
                Id = reader.GetInt64("Id"),
                LeadId = reader.GetInt64("LeadId"),
                SalesRepId = reader.GetInt64("SalesRepId"),
                OverseenByManagerId = reader.GetNullableInt64("OverseenByManagerId"),
                TotalAmount = reader.GetDecimal("TotalAmount"),
                IsLocked = reader.GetBoolean("IsLocked"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }

        private static OrderDto ConstructOrderDto(DbDataReader reader)
        {
            return new OrderDto
            {
                Id = reader.GetInt64("Id"),
                SalesRepId = reader.GetInt64("SalesRepId"),
                LeadName = reader.GetString("LeadName"),
                LeadEmail = reader.GetString("LeadEmail"),
                SalesRepName = reader.GetString("SalesRepName"),
                TotalAmount = reader.GetDecimal("TotalAmount"),
                IsLocked = reader.GetBoolean("IsLocked"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }
    }
}
