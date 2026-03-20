using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.Commands;
using SalesPlatform.Application.Orders;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class DeleteOrderItemsByOrderIdHandler(
        ILogger<DeleteOrderItemsByOrderIdHandler> logger,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : ICommandHandler<DeleteOrderItemsByOrderIdCommand>
    {
        public async Task Handle(
            DeleteOrderItemsByOrderIdCommand command,
            CancellationToken cancellationToken
        )
        {
            var order =
                await orderRepo.GetById(command.OrderId, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {command.OrderId} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                employeeRepo.IsManagedBy,
                cancellationToken
            );

            await unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                await orderItemRepo.DeleteByOrderId(command.OrderId, cancellationToken);
                await orderRepo.UpdateTotalAmount(command.OrderId, 0, cancellationToken);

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
