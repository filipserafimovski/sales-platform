using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.Orders;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class DeleteOrderItemsByOrderIdHandler(
        ILogger<DeleteOrderItemsByOrderIdHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<DeleteOrderItemsByOrderIdCommand>
    {
        public async Task Handle(
            DeleteOrderItemsByOrderIdCommand command,
            CancellationToken cancellationToken
        )
        {
            var order =
                await repository.Orders.GetById(command.OrderId, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {command.OrderId} not found");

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

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                await repository.OrderItems.DeleteByOrderId(command.OrderId, cancellationToken);
                await repository.Orders.UpdateTotalAmount(command.OrderId, 0, cancellationToken);

                await unitOfWork.CommitAsync(cancellationToken);

                await HandlerHelpers.InvalidateCachedRevenueCollections(
                    repository,
                    cache,
                    order,
                    cancellationToken
                );

                logger.LogInformation(
                    "Employee {EmployeeId} deleted all orderItems on order {OrderId}",
                    currentUser.EmployeeId,
                    command.OrderId
                );
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "DeleteOrderItemsByOrderId {OrderId} unsuccessful",
                    command.OrderId
                );

                await unitOfWork.RollbackAsync();
                throw;
            }
        }
    }
}
