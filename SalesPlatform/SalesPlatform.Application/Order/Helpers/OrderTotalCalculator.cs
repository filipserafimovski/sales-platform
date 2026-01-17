using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Helpers
{
    public class OrderTotalCalculator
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
            decimal totalAmount = 0;

            foreach (var item in items)
            {
                var lineAmount =
                    item.UnitPrice *
                    item.Quantity *
                    (100 - item.DiscountPercent) / 100;

                totalAmount += lineAmount;
            }

            return totalAmount;
        }
    }
}
