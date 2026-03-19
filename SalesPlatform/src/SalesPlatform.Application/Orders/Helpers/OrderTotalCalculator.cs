using SalesPlatform.Application.OrderItems.DTOs;

namespace SalesPlatform.Application.Orders.Helpers
{
    public static class OrderTotalCalculator
    {
        public static decimal ComputeTotal(IEnumerable<OrderItemDto> items)
        {
            if (items is null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            return items.Sum(item =>
                ComputeLineTotal(item.Quantity, item.UnitPrice, item.DiscountPercent)
            );
        }

        public static decimal ComputeLineTotal(int quantity, decimal unitPrice, int discountPercent)
        {
            if (unitPrice < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unitPrice));
            }

            if (discountPercent is < 0 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(discountPercent));
            }

            if (quantity <= 0)
            {
                return 0m;
            }

            var gross = quantity * unitPrice;
            var discountAmount = gross * discountPercent / 100m;
            var net = gross - discountAmount;

            return Math.Round(net, 2, MidpointRounding.AwayFromZero);
        }
    }
}
