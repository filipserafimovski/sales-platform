using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IOrderRepository
    {
        public async Task<long> Create(Order order, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO operations_Orders
                    (LeadId, SalesRepId, TotalAmount, CreatedAt)
                VALUES
                    (@leadId, @salesRepId, @totalAmount, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@leadId", order.LeadId);
            cmd.AddParameter("@salesRepId", order.SalesRepId);
            cmd.AddParameter("@totalAmount", order.TotalAmount);
            cmd.AddParameter("@createdAt", order.CreatedAt);

            return Convert.ToInt64(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<IReadOnlyList<OrderDto>> GetAll(CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql, asDto: true);
            sql.AppendLine("WHERE o.IsDeleted = 0;");

            var orders = new List<OrderDto>();

            await using var cmd = CreateCommand(sql.ToString());
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                orders.Add(ConstructOrderDto(reader));
            }

            return orders;
        }

        public async Task<Order?> GetById(long id, CancellationToken cancellationToken)
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql);
            sql.AppendLine("WHERE o.Id = @id");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddParameter("@id", id);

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
            sql.AppendLine("WHERE o.Id = @id");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructOrderDto(reader);
        }

        public async Task<IReadOnlyList<OrderDto>> GetByCompanyId(
            long companyId,
            CancellationToken cancellationToken
        )
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql, asDto: true);
            sql.AppendLine("WHERE c.CompanyId = @companyId");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            var list = new List<OrderDto>();

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructOrderDto(reader));
            }

            return list;
        }

        public async Task<int> Delete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                UPDATE operations_Orders 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<OrderDto>> GetBySalesReps(
            IReadOnlyList<long> salesRepIds,
            CancellationToken cancellationToken
        )
        {
            if (salesRepIds.Count == 0)
            {
                return [];
            }

            var sql = new StringBuilder();
            AppendOrderSelect(sql, asDto: true);
            sql.AppendLine("WHERE o.SalesRepId IN (salesRepIds)");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddInParameters("salesRepId", salesRepIds, out var inClause);
            cmd.CommandText = cmd.CommandText.Replace("salesRepIds", inClause);

            var results = new List<OrderDto>();

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(ConstructOrderDto(reader));
            }

            return results;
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

            await using var cmd = CreateCommand(sql);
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

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@leadId", leadId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        private static void AppendOrderSelect(StringBuilder sb, bool asDto = false)
        {
            sb.AppendLine(
                """
                SELECT
                    o.Id,
                    o.LeadId,
                    o.SalesRepId,
                    o.TotalAmount,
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

            sb.AppendLine("FROM operations_Orders o");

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
                TotalAmount = reader.GetDecimal("TotalAmount"),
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
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }
    }
}
