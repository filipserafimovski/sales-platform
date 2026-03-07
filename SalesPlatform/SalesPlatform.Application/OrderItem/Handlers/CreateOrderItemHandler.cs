using SalesPlatform.Domain.Discounts;
using SalesPlatform.Application.Order;
using SalesPlatform.Domain.Validation;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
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
    ) : ICommandHandler<CreateOrderItemCommand, long>
    {
        public async Task<long> Handle(CreateOrderItemCommand command)
        {
            Validate(command);

            var order = await orderRepo.GetById(command.OrderId)
                ?? throw new NotFoundException($"Order with Id = {command.OrderId} not found");

            // Rationale: if you can view the order, you can create orderItems on it
            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                employeeRepo.IsManagedBy
            );

            var item = new Entities.OrderItem
            {
                OrderId = command.OrderId,
                ProductId = command.ProductId,
                Quantity = command.Quantity,
                UnitPrice = command.UnitPrice,
                CreatedAt = DateTime.UtcNow
            };

            var orderItemId = await orderItemRepo.Create(item);

            // New item added to order, reevaluate total
            await OrderTotalCalculator.Calculate(
                command.OrderId,
                orderRepo,
                orderItemRepo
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
