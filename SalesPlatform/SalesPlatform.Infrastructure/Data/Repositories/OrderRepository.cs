using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderRepository(IDbConnectionFactory factory) : IOrderRepository
    {
        private readonly IDbConnectionFactory _factory = factory;

        public async Task<long> Create(Order order)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = $"""
                INSERT INTO operations_Orders
                    (LeadId, SalesRepId, TotalAmount, CreatedAt)
                VALUES
                    (@leadId, @salesRepId, @totalAmount, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = db.CreateCommand(sql);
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
                FROM operations_Orders;
                """;

            var orders = new List<Order>();

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                orders.Add(ConstructOrder(reader));
            }

            return orders;
        }

        public async Task<Order?> GetById(long id)
        {
            await using var db = await _factory.OpenConnectionAsync();
            
            var sql = $"""
                SELECT Id, LeadId, SalesRepId, TotalAmount, CreatedAt
                FROM operations_Orders
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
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
            await using var db = await _factory.OpenConnectionAsync();
            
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
                WHERE c.CompanyId = @companyId;
                """;

            var list = new List<Order>();

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@companyId", companyId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructOrder(reader));
            }

            return list;
        }

        public async Task Delete(long id)
        {
            await using var db = await _factory.OpenConnectionAsync();
            
            var sql = $"""
                DELETE 
                FROM operations_Orders 
                WHERE Id = @id;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<Order>> GetBySalesReps(IReadOnlyList<long> salesRepIds)
        {
            await using var db = await _factory.OpenConnectionAsync();
            
            if (salesRepIds.Count == 0)
            {
                return [];
            }

            var sql = $"""
                SELECT Id, LeadId, SalesRepId, TotalAmount, CreatedAt
                FROM operations_Orders
                WHERE SalesRepId IN (salesRepIds)
                """;

            await using var cmd = db.CreateCommand(sql);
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

        public async Task UpdateTotalAmount(long orderId, decimal totalAmount)
        {
            await using var db = await _factory.OpenConnectionAsync();
            
            var sql = $"""
                UPDATE operations_Orders
                SET TotalAmount = @totalAmount
                WHERE Id = @orderId;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@totalAmount", totalAmount);
            cmd.AddParameter("@orderId", orderId);

            var rowsAffected = await cmd.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                throw new InvalidOperationException($"Order {orderId} was not found.");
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
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}
