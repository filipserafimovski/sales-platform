using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Helpers
{
    public static class OrderTotalCalculator
    {
        // ToDo: Add in future BulkCreateOrderItems, perhaps Update/DeleteOrderItem(id)
        public static async Task Calculate(
            long orderId,
            IOrderRepository orderRepo,
            IOrderItemRepository orderItemRepo
        )
        {
            var orderItems = await orderItemRepo.GetByOrderId(orderId);
            await orderRepo.UpdateTotalAmount(orderId, ComputeTotal(orderItems));
        }

        public static decimal ComputeTotal(IEnumerable<Entities.OrderItem> items)
        {
            return items.Sum(item => item.UnitPrice * item.Quantity * (100 - item.DiscountPercent) / 100);
        }
    }
}
