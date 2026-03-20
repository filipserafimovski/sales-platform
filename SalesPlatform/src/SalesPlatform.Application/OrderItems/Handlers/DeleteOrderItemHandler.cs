using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.Orders;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.OrderItems.Handlers;

public class DeleteOrderItemHandler(
    ILogger<DeleteOrderItemHandler> logger,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IOrderItemRepository orderItemRepo,
    IOrderRepository orderRepo,
    IEmployeeRepository employeeRepo
) : ICommandHandler<DeleteOrderItemCommand>
{
    public async Task Handle(DeleteOrderItemCommand command, CancellationToken cancellationToken)
    {
        var orderItem =
            await orderItemRepo.GetById(command.Id, cancellationToken)
            ?? throw new NotFoundException($"OrderItem with Id = {command.Id} not found");

        var order =
            await orderRepo.GetById(orderItem.OrderId, cancellationToken)
            ?? throw new NotFoundException(
                $"Order referenced by OrderItem with Id = {command.Id} not found"
            );

        await OrderGuards.EnsureCanView(
            currentUser,
            order,
            employeeRepo.IsManagedBy,
            cancellationToken
        );

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await orderItemRepo.Delete(command.Id, cancellationToken);

            await orderRepo.UpdateTotalAmount(
                order.Id,
                OrderTotalCalculator.ComputeTotal(
                    await orderItemRepo.GetByOrderId(order.Id, cancellationToken)
                ),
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
            logger.LogError(ex, "DeleteOrderItem {OrderItemId} unsuccessful", command.Id);

            await unitOfWork.RollbackAsync();

            throw;
        }
    }
}
