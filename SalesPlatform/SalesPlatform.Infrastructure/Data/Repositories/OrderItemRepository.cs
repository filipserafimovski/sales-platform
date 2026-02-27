using System.Data;
using System.Data.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderItemRepository(IDbConnectionFactory factory) : IOrderItemRepository
    {
        private readonly IDbConnectionFactory _factory = factory;

        public async Task<long> Create(OrderItem item)
        {
            await using var db = await _factory.OpenConnectionAsync();
            
            var sql = $"""
                       INSERT INTO operations_OrderItems
                           (OrderId, ProductId, Quantity, UnitPrice, DiscountPercent, CreatedAt)
                       VALUES
                           (@orderId, @productId, @quantity, @unitPrice, @discountPercent, @createdAt);
                       SELECT LAST_INSERT_ID();
                       """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@orderId", item.OrderId);
            cmd.AddParameter("@productId", item.ProductId);
            cmd.AddParameter("@quantity", item.Quantity);
            cmd.AddParameter("@unitPrice", item.UnitPrice);
            cmd.AddParameter("@discountPercent", item.DiscountPercent);
            cmd.AddParameter("@createdAt", item.CreatedAt);

            return Convert.ToInt64(await cmd.ExecuteScalarAsync());
        }

        public async Task<IReadOnlyList<OrderItem>> GetByOrderId(long orderId)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = $"""
                SELECT Id, OrderId, ProductId, Quantity, UnitPrice, DiscountPercent, CreatedAt
                FROM operations_OrderItems
                WHERE OrderId = @orderId;
                """;

            var list = new List<OrderItem>();

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@orderId", orderId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ConstructOrderItem(reader));
            }

            return list;
        }

        public async Task DeleteByOrderId(long orderId)
        {
            await using var db = await _factory.OpenConnectionAsync();

            var sql = $"""
                DELETE FROM operations_OrderItems 
                WHERE OrderId = @orderId;
                """;

            await using var cmd = db.CreateCommand(sql);
            cmd.AddParameter("@orderId", orderId);
            await cmd.ExecuteNonQueryAsync();
        }

        private static OrderItem ConstructOrderItem(DbDataReader reader)
        {
            return new OrderItem
            {
                Id = reader.GetInt64("Id"),
                OrderId = reader.GetInt64("OrderId"),
                ProductId = reader.GetInt64("ProductId"),
                Quantity = reader.GetInt32("Quantity"),
                UnitPrice = reader.GetDecimal("UnitPrice"),
                DiscountPercent = reader.GetInt32("DiscountPercent"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
    }
}
