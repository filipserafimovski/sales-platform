using SalesPlatform.Domain.Discounts;
using SalesPlatform.Application.Order;
using SalesPlatform.Domain.Validation;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Helpers;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.OrderItem.Commands;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class CreateOrderItemHandler(
        ICurrentUser currentUser,
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    )
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IOrderItemRepository _orderItemRepo = orderItemRepo;
        private readonly IOrderRepository _orderRepo = orderRepo;
        private readonly IEmployeeRepository _employeeRepo = employeeRepo;

        public async Task<long> Handle(CreateOrderItemCommand command)
        {
            Validate(command);

            var order = await _orderRepo.GetById(command.OrderId)
                ?? throw new InvalidOperationException("Order not found");

            // Rationale: if you can view the order, you can create orderItems on it
            await OrderGuards.EnsureCanView(
                _currentUser,
                order,
                _employeeRepo.IsManagedBy
            );

            var item = new Entities.OrderItem
            {
                OrderId = command.OrderId,
                ProductId = command.ProductId,
                Quantity = command.Quantity,
                UnitPrice = command.UnitPrice,
                CreatedAt = DateTime.UtcNow
            };

            var orderItemId = await _orderItemRepo.Create(item);

            // New item added to order, reevaluate total
            await OrderTotalCalculator.Calculate(
                command.OrderId,
                _orderRepo,
                _orderItemRepo
            );

            return orderItemId;
        }

        private static void Validate(CreateOrderItemCommand command)
        {
            OrderItemValidator.Validate(
                quantity: command.Quantity,
                unitPrice: command.UnitPrice,
                discountPercent: command.DiscountPercent
            );

            DiscountStrategyFactory
                .Get(command.Quantity)
                .EnsureAllowed(command.DiscountPercent);
        }
    }
}
