using System.Data;
using System.Data.Common;
using System.Text;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Data.Repositories
{
    public class OrderItemRepository(IUnitOfWork unitOfWork)
        : RepositoryBase(unitOfWork),
            IOrderItemRepository
    {
        public async Task<long> Create(OrderItem item, CancellationToken cancellationToken)
        {
            var sql = $"""
                INSERT INTO operations_OrderItems
                    (OrderId, ProductId, Quantity, UnitPrice, DiscountPercent, CreatedAt)
                VALUES
                    (@orderId, @productId, @quantity, @unitPrice, @discountPercent, @createdAt);
                SELECT LAST_INSERT_ID();
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@orderId", item.OrderId);
            cmd.AddParameter("@productId", item.ProductId);
            cmd.AddParameter("@quantity", item.Quantity);
            cmd.AddParameter("@unitPrice", item.UnitPrice);
            cmd.AddParameter("@discountPercent", item.DiscountPercent);
            cmd.AddParameter("@createdAt", item.CreatedAt);

            return Convert.ToInt64(await cmd.ExecuteScalarAsync(cancellationToken));
        }

        public async Task<IReadOnlyList<OrderItemDto>> GetByOrderId(
            long orderId,
            CancellationToken cancellationToken
        )
        {
            var sb = new StringBuilder();
            AppendOrderItemSelect(sb, asDto: true);
            sb.AppendLine(
                """
                WHERE oi.OrderId = @orderId
                ORDER BY oi.CreatedAt ASC;
                """
            );

            var list = new List<OrderItemDto>();

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@orderId", orderId);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(ConstructOrderItemDto(reader));
            }

            return list;
        }

        public async Task HardDeleteByOrderId(long orderId, CancellationToken cancellationToken)
        {
            var sql = $"""
                DELETE FROM operations_OrderItems 
                WHERE OrderId = @orderId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@orderId", orderId);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<int> HardDeleteByLeadId(long leadId, CancellationToken cancellationToken)
        {
            var sql = """
                DELETE oi
                FROM operations_OrderItems oi
                INNER JOIN operations_Orders o
                    ON o.Id = oi.OrderId
                WHERE o.LeadId = @leadId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@leadId", leadId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<long>> GetOrderIdsByProductId(
            long productId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                SELECT DISTINCT OrderId
                FROM operations_OrderItems
                WHERE ProductId = @productId
                ORDER BY OrderId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@productId", productId);

            var orderIds = new List<long>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                orderIds.Add(reader.GetInt64("OrderId"));
            }

            return orderIds;
        }

        public async Task<int> HardDeleteByProductId(
            long productId,
            CancellationToken cancellationToken
        )
        {
            var sql = """
                DELETE
                FROM operations_OrderItems
                WHERE ProductId = @productId;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@productId", productId);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<OrderItem?> GetById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();
            AppendOrderItemSelect(sb);
            sb.AppendLine(
                """
                WHERE oi.Id = @id
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructOrderItem(reader);
        }

        public async Task<OrderItemDto?> GetDtoById(long id, CancellationToken cancellationToken)
        {
            var sb = new StringBuilder();
            AppendOrderItemSelect(sb, asDto: true);
            sb.AppendLine(
                """
                WHERE oi.Id = @id
                """
            );

            await using var cmd = await CreateCommand(sb.ToString(), cancellationToken);
            cmd.AddParameter("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return ConstructOrderItemDto(reader);
        }

        public async Task<int> HardDelete(long id, CancellationToken cancellationToken)
        {
            var sql = $"""
                DELETE 
                FROM operations_OrderItems
                WHERE Id = @id;
                """;

            await using var cmd = await CreateCommand(sql, cancellationToken);
            cmd.AddParameter("@id", id);

            return await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void AppendOrderItemSelect(StringBuilder sb, bool asDto = false)
        {
            sb.AppendLine(
                """
                SELECT
                    oi.Id,
                    oi.Quantity,
                    oi.UnitPrice,
                    oi.DiscountPercent,
                    oi.CreatedAt
                """
            );

            sb.AppendLine(
                !asDto
                    ? """
                    , oi.OrderId,
                      oi.ProductId
                    """
                    : ", p.Name AS ProductName"
            );

            sb.AppendLine(
                """
                FROM operations_OrderItems oi
                """
            );

            if (asDto)
            {
                sb.AppendLine(
                    """
                    JOIN operations_Products p
                        ON p.Id = oi.ProductId
                    """
                );
            }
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
                CreatedAt = reader.GetDateTime("CreatedAt"),
            };
        }

        private static OrderItemDto ConstructOrderItemDto(DbDataReader reader)
        {
            var quantity = reader.GetInt32("Quantity");
            var unitPrice = reader.GetDecimal("UnitPrice");
            var discountPercent = reader.GetInt32("DiscountPercent");

            return new OrderItemDto
            {
                Id = reader.GetInt64("Id"),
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
