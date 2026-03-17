using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.Orders;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Discounts;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class CreateOrderItemHandler(
        ILogger<CreateOrderItemHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo,
        IProductRepository productRepo
    ) : ICommandHandler<CreateOrderItemCommand, long>
    {
        public async Task<long> Handle(CreateOrderItemCommand command)
        {
            var order =
                await orderRepo.GetById(command.OrderId)
                ?? throw new NotFoundException($"Order with Id = {command.OrderId} not found");

            var product =
                await productRepo.GetById(command.ProductId)
                ?? throw new NotFoundException($"Product with Id = {command.ProductId} not found");

            Validate(command, product);

            // Rationale: if you can view the order, you can create orderItems on it
            await OrderGuards.EnsureCanView(currentUser, order, employeeRepo.IsManagedBy);

            await unitOfWork.BeginTransactionAsync();
            try
            {
                var orderItemId = await orderItemRepo.Create(
                    new OrderItem
                    {
                        OrderId = command.OrderId,
                        ProductId = command.ProductId,
                        Quantity = command.Quantity,
                        UnitPrice = product.Price,
                        DiscountPercent = command.DiscountPercent,
                        CreatedAt = DateTime.UtcNow,
                    }
                );

                await orderRepo.UpdateTotalAmount(
                    command.OrderId,
                    OrderTotalCalculator.ComputeTotal(
                        await orderItemRepo.GetByOrderId(command.OrderId)
                    )
                );

                await unitOfWork.CommitAsync();

                logger.LogInformation(
                    "Employee {EmployeeId} added OrderItem {OrderItemId} on Order {OrderId}",
                    currentUser.EmployeeId,
                    orderItemId,
                    command.OrderId
                );

                return orderItemId;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Attempt by {EmployeeId} to create an order item on order {OrderId} failed",
                    currentUser.EmployeeId,
                    command.OrderId
                );

                await unitOfWork.RollbackAsync();
                throw;
            }
        }

        private static void Validate(CreateOrderItemCommand command, ProductDto product)
        {
            OrderItemValidator.Validate(
                quantity: command.Quantity,
                unitPrice: product.Price,
                discountPercent: command.DiscountPercent
            );

            DiscountStrategyFactory.Get(command.Quantity).EnsureAllowed(command.DiscountPercent);
        }
    }
}
