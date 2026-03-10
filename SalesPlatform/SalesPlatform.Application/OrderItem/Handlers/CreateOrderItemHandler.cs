using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order;
using SalesPlatform.Application.Order.Helpers;
using SalesPlatform.Application.OrderItem.Commands;
using SalesPlatform.Domain.Discounts;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Domain.Validation;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class CreateOrderItemHandler(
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
                    new Entities.OrderItem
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

                return orderItemId;
            }
            catch
            {
                await unitOfWork.RollbackAsync();
                throw;
            }
        }

        private static void Validate(CreateOrderItemCommand command, Entities.Product product)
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
