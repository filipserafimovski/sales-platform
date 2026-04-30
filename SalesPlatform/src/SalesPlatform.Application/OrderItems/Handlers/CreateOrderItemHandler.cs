using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.Orders;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Domain.Discounts;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class CreateOrderItemHandler(
        ILogger<CreateOrderItemHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository,
        ICache cache,
        BusinessPolicyOptions businessPolicy
    ) : ICommandHandler<CreateOrderItemCommand, long>
    {
        public CreateOrderItemHandler(
            ILogger<CreateOrderItemHandler> logger,
            ICurrentUser currentUser,
            IUnitOfWork unitOfWork,
            IRepository repository,
            ICache cache
        )
            : this(
                logger,
                currentUser,
                unitOfWork,
                repository,
                cache,
                BusinessPolicyOptions.FromEnvironment()
            ) { }

        public async Task<long> Handle(
            CreateOrderItemCommand command,
            CancellationToken cancellationToken
        )
        {
            var order =
                await repository.Orders.GetById(command.OrderId, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {command.OrderId} not found");

            var product =
                await repository.Products.GetById(command.ProductId, cancellationToken)
                ?? throw new NotFoundException($"Product with Id = {command.ProductId} not found");

            var salesRep =
                await repository.Employees.GetById(order.SalesRepId, cancellationToken)
                ?? throw new NotFoundException($"SalesRep with Id = {order.SalesRepId} not found");

            Validate(command, product, businessPolicy);

            // Rationale: if you can view the order, you can create orderItems on it
            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                repository.Employees.IsManagedBy,
                cancellationToken
            );
            OrderGuards.EnsureCanMutateOrderItems(currentUser, order);

            if (order.IsLocked)
            {
                throw new ForbiddenException(
                    "Order is locked and its line items cannot be changed."
                );
            }

            if (command.ProductId != salesRep.CurrentProductId)
            {
                logger.LogWarning(
                    "SalesRep {SalesRepId} sold product {ProductId} while assigned to product {CurrentProductId}",
                    salesRep.Id,
                    command.ProductId,
                    salesRep.CurrentProductId
                );
            }

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var orderItemId = await repository.OrderItems.Create(
                    new OrderItem
                    {
                        OrderId = command.OrderId,
                        ProductId = command.ProductId,
                        Quantity = command.Quantity,
                        UnitPrice = product.Price,
                        DiscountPercent = command.DiscountPercent,
                        CreatedAt = DateTime.UtcNow,
                    },
                    cancellationToken
                );

                await repository.Orders.UpdateTotalAmount(
                    command.OrderId,
                    OrderTotalCalculator.ComputeTotal(
                        await repository.OrderItems.GetByOrderId(command.OrderId, cancellationToken)
                    ),
                    cancellationToken
                );

                await unitOfWork.CommitAsync(cancellationToken);

                await HandlerHelpers.InvalidateCachedRevenueCollections(
                    repository,
                    cache,
                    order,
                    cancellationToken
                );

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

        private static void Validate(
            CreateOrderItemCommand command,
            Product product,
            BusinessPolicyOptions businessPolicy
        )
        {
            OrderItemValidator.Validate(
                quantity: command.Quantity,
                unitPrice: product.Price,
                discountPercent: command.DiscountPercent
            );

            DiscountStrategyFactory
                .Get(command.Quantity, businessPolicy.DiscountPolicy)
                .EnsureAllowed(command.DiscountPercent);
        }
    }
}
