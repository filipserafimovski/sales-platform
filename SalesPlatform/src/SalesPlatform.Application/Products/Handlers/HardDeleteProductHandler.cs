using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Helpers;
using SalesPlatform.Application.Products.Commands;

namespace SalesPlatform.Application.Products.Handlers
{
    public class HardDeleteProductHandler(
        ILogger<HardDeleteProductHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<HardDeleteProductCommand>
    {
        public async Task Handle(
            HardDeleteProductCommand command,
            CancellationToken cancellationToken
        )
        {
            ProductGuards.EnsureCanDelete(currentUser);

            var product =
                await repository.Products.GetById(command.Id, cancellationToken, deletedOnly: true)
                ?? throw new NotFoundException($"Deleted product with Id = {command.Id} not found");

            var assignedEmployeeCount = await repository.Employees.CountAssignedToProduct(
                command.Id,
                cancellationToken
            );
            if (assignedEmployeeCount > 0)
            {
                throw new BusinessRuleException(
                    $"Product cannot be deleted while assigned to {assignedEmployeeCount} active employee(s)."
                );
            }

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var affectedOrderIds = await repository.OrderItems.GetOrderIdsByProductId(
                    product.Id,
                    cancellationToken
                );

                var deletedOrderItems = await repository.OrderItems.HardDeleteByProductId(
                    product.Id,
                    cancellationToken
                );

                foreach (var orderId in affectedOrderIds)
                {
                    var newTotal = OrderTotalCalculator.ComputeTotal(
                        await repository.OrderItems.GetByOrderId(orderId, cancellationToken)
                    );

                    await repository.Orders.UpdateTotalAmount(orderId, newTotal, cancellationToken);
                }

                var affectedRows = await repository.Products.HardDelete(
                    product.Id,
                    cancellationToken
                );
                if (affectedRows <= 0)
                {
                    throw new NotFoundException(
                        $"Deleted product with Id = {command.Id} not found"
                    );
                }

                await unitOfWork.CommitAsync(cancellationToken);

                await HandlerHelpers.InvalidateCachedProductsCollection(cache, cancellationToken);
                await HandlerHelpers.InvalidateAffectedCaches(
                    cache,
                    repository,
                    noCallListEntries: 0,
                    cancellationToken
                );

                logger.LogInformation(
                    "Employee {EmployeeId} hard deleted product {ProductId}. OrderItems={OrderItemCount}, OrdersRecalculated={OrderCount}",
                    currentUser.EmployeeId,
                    command.Id,
                    deletedOrderItems,
                    affectedOrderIds.Count
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "HardDeleteProduct {ProductId} unsuccessful", command.Id);

                await unitOfWork.RollbackAsync();

                throw;
            }
        }
    }
}
