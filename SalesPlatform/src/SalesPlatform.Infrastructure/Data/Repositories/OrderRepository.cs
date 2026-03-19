using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IOrderRepository
    {
        public async Task<long> Create(Order order)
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

            return Convert.ToInt64(await cmd.ExecuteScalarAsync());
        }

        public async Task<IReadOnlyList<OrderDto>> GetAll()
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql);
            sql.AppendLine("WHERE o.IsDeleted = 0;");

            var orders = new List<OrderDto>();

            await using var cmd = CreateCommand(sql.ToString());
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                orders.Add(ConstructOrder(reader));
            }

            return orders;
        }

        public async Task<OrderDto?> GetById(long id)
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql);
            sql.AppendLine("WHERE o.Id = @id");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructOrder(reader);
        }

        public async Task<IReadOnlyList<OrderDto>> GetByCompanyId(long companyId)
        {
            var sql = new StringBuilder();
            AppendOrderSelect(sql);
            sql.AppendLine("WHERE c.CompanyId = @companyId");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            var list = new List<OrderDto>();

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructOrder(reader));
            }

            return list;
        }

        public async Task<int> Delete(long id)
        {
            var sql = $"""
                UPDATE operations_Orders 
                SET IsDeleted = 1
                WHERE Id = @id
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<OrderDto>> GetBySalesReps(IReadOnlyList<long> salesRepIds)
        {
            if (salesRepIds.Count == 0)
            {
                return [];
            }

            var sql = new StringBuilder();
            AppendOrderSelect(sql);
            sql.AppendLine("WHERE o.SalesRepId IN (salesRepIds)");
            sql.AppendLine("    AND o.IsDeleted = 0;");

            await using var cmd = CreateCommand(sql.ToString());
            cmd.AddInParameters("salesRepId", salesRepIds, out var inClause);
            cmd.CommandText = cmd.CommandText.Replace("salesRepIds", inClause);

            var results = new List<OrderDto>();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(ConstructOrder(reader));
            }

            return results;
        }

        public async Task<int> UpdateTotalAmount(long orderId, decimal totalAmount)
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

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> ExistsForLead(long leadId)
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

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader.GetInt32(0) == 1;
            }

            return false;
        }

        private static OrderDto ConstructOrder(DbDataReader reader)
        {
            return new OrderDto
            {
                Id = reader.GetInt64("Id"),
                LeadName = reader.GetString("LeadName"),
                LeadEmail = reader.GetString("LeadEmail"),
                SalesRepId = reader.GetInt64("SalesRepId"),
                SalesRepName = reader.GetString("SalesRepName"),
                TotalAmount = reader.GetDecimal("TotalAmount"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }

        private static void AppendOrderSelect(StringBuilder sb)
        {
            sb.AppendLine(
                """
                SELECT
                    o.Id,
                    c.Name AS LeadName,
                    c.Email AS LeadEmail,
                    e.Name AS SalesRepName,
                    o.TotalAmount,
                    o.CreatedAt,
                    o.SalesRepId
                FROM operations_Orders o
                JOIN sales_Leads l ON o.LeadId = l.Id
                JOIN sales_Contacts c ON l.ContactId = c.Id
                JOIN operations_Employees e ON o.SalesRepId = e.Id
                """
            );
        }
    }
}
