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

namespace SalesPlatform.Application.OrderItems.Handlers;

public class HardDeleteOrderItemHandler(
    ILogger<HardDeleteOrderItemHandler> logger,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IRepository repository,
    ICache cache
) : ICommandHandler<HardDeleteOrderItemCommand>
{
    public async Task Handle(
        HardDeleteOrderItemCommand command,
        CancellationToken cancellationToken
    )
    {
        var orderItem =
            await repository.OrderItems.GetById(command.Id, cancellationToken)
            ?? throw new NotFoundException($"OrderItem with Id = {command.Id} not found");

        var order =
            await repository.Orders.GetById(orderItem.OrderId, cancellationToken)
            ?? throw new NotFoundException(
                $"Order referenced by OrderItem with Id = {command.Id} not found"
            );

        await OrderGuards.EnsureCanView(
            currentUser,
            order,
            repository.Employees.IsManagedBy,
            cancellationToken
        );
        OrderGuards.EnsureCanMutateOrderItems(currentUser, order);

        if (order.IsLocked)
        {
            throw new ForbiddenException("Order is locked and its line items cannot be changed.");
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await repository.OrderItems.HardDelete(command.Id, cancellationToken);

            await repository.Orders.UpdateTotalAmount(
                order.Id,
                OrderTotalCalculator.ComputeTotal(
                    await repository.OrderItems.GetByOrderId(order.Id, cancellationToken)
                ),
                cancellationToken
            );

            await unitOfWork.CommitAsync(cancellationToken);

            await HandlerHelpers.InvalidateCachedRevenueCollections(
                cache,
                order,
                cancellationToken
            );

            logger.LogInformation(
                "Employee {EmployeeId} deleted orderItem {OrderItemId} on order {OrderId}",
                currentUser.EmployeeId,
                order.Id,
                command.Id
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "HardDeleteOrderItem {OrderItemId} unsuccessful", command.Id);

            await unitOfWork.RollbackAsync();

            throw;
        }
    }
}
