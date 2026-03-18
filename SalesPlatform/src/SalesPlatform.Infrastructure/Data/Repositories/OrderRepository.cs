using System.Data;
using System.Data.Common;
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

        public async Task<IReadOnlyList<Order>> GetAll()
        {
            var sql = $"""
                SELECT Id, LeadId, SalesRepId, TotalAmount, CreatedAt
                FROM operations_Orders
                WHERE IsDeleted = 0;
                """;

            var orders = new List<Order>();

            await using var cmd = CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                orders.Add(ConstructOrder(reader));
            }

            return orders;
        }

        public async Task<Order?> GetById(long id)
        {
            var sql = $"""
                SELECT Id, LeadId, SalesRepId, TotalAmount, CreatedAt
                FROM operations_Orders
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

            return ConstructOrder(reader);
        }

        public async Task<IReadOnlyList<Order>> GetByCompanyId(long companyId)
        {
            var sql = $"""
                SELECT 
                    o.Id, 
                    o.LeadId, 
                    o.SalesRepId, 
                    o.TotalAmount, 
                    o.CreatedAt
                FROM operations_Orders o
                INNER JOIN sales_Leads l on l.Id = o.LeadId
                INNER JOIN sales_Contacts c on c.Id = l.ContactId
                WHERE c.CompanyId = @companyId
                    AND o.IsDeleted = 0;
                """;

            var list = new List<Order>();

            await using var cmd = CreateCommand(sql);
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

        public async Task<IReadOnlyList<Order>> GetBySalesReps(IReadOnlyList<long> salesRepIds)
        {
            if (salesRepIds.Count == 0)
            {
                return [];
            }

            var sql = $"""
                SELECT Id, LeadId, SalesRepId, TotalAmount, CreatedAt
                FROM operations_Orders
                WHERE SalesRepId IN (salesRepIds)
                    AND IsDeleted = 0;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddInParameters("salesRepId", salesRepIds, out var inClause);
            cmd.CommandText = cmd.CommandText.Replace("salesRepIds", inClause);

            var results = new List<Order>();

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
    }
}
