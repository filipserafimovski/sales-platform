using System.Data;
using System.Data.Common;
using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderItemRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IOrderItemRepository
    {
        public async Task<long> Create(OrderItem item)
        {
            var sql = $"""
                INSERT INTO operations_OrderItems
                    (OrderId, ProductId, Quantity, UnitPrice, DiscountPercent, CreatedAt)
                VALUES
                    (@orderId, @productId, @quantity, @unitPrice, @discountPercent, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@orderId", item.OrderId);
            cmd.AddParameter("@productId", item.ProductId);
            cmd.AddParameter("@quantity", item.Quantity);
            cmd.AddParameter("@unitPrice", item.UnitPrice);
            cmd.AddParameter("@discountPercent", item.DiscountPercent);
            cmd.AddParameter("@createdAt", item.CreatedAt);

            return Convert.ToInt64(await cmd.ExecuteScalarAsync());
        }

        public async Task<IReadOnlyList<OrderItemDto>> GetByOrderId(long orderId)
        {
            var sql = $"""
                SELECT 
                    oi.Id,
                    oi.OrderId,
                    p.Name AS ProductName, 
                    oi.Quantity, 
                    oi.UnitPrice, 
                    oi.DiscountPercent
                FROM operations_OrderItems oi
                JOIN operations_Products p
                    ON p.Id = oi.ProductId
                WHERE OrderId = @orderId
                ORDER BY oi.CreatedAt ASC;
                """;

            var list = new List<OrderItemDto>();

            await using var cmd = CreateCommand(sql);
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
            var sql = $"""
                DELETE FROM operations_OrderItems 
                WHERE OrderId = @orderId;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@orderId", orderId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<OrderItemDto?> GetById(long id)
        {
            var sql = $"""
                SELECT 
                    oi.Id,
                    oi.OrderId,
                    p.Name AS ProductName, 
                    oi.Quantity, 
                    oi.UnitPrice, 
                    oi.DiscountPercent
                FROM operations_OrderItems oi
                JOIN operations_Products p
                    ON p.Id = oi.ProductId
                WHERE Id = @id
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return ConstructOrderItem(reader);
        }

        public async Task<int> Delete(long id)
        {
            var sql = $"""
                DELETE 
                FROM operations_OrderItems
                WHERE Id = @id;
                """;

            await using var cmd = CreateCommand(sql);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        private static OrderItemDto ConstructOrderItem(DbDataReader reader)
        {
            var quantity = reader.GetInt32("Quantity");
            var unitPrice = reader.GetDecimal("UnitPrice");
            var discountPercent = reader.GetInt32("DiscountPercent");

            return new OrderItemDto
            {
                Id = reader.GetInt64("Id"),
                OrderId = reader.GetInt64("OrderId"),
                ProductName = reader.GetString("ProductName"),
                Quantity = quantity,
                UnitPrice = unitPrice,
                DiscountPercent = discountPercent,
                LineTotal = OrderTotalCalculator.ComputeLineTotal(
                    quantity,
                    unitPrice,
                    discountPercent
                ),
            };
        }
    }
}
