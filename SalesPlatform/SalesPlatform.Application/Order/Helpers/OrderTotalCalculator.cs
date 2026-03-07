using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Order.Helpers
{
    public static class OrderTotalCalculator
    {
        // ToDo: Add Update/Delete OrderItem(id), and remember to add this at the end
        public static decimal ComputeTotal(IEnumerable<Entities.OrderItem> items)
        {
            return items.Sum(item => 
                item.UnitPrice 
                * item.Quantity 
                * (100 - item.DiscountPercent) 
                / 100
            );
        }
    }
}
