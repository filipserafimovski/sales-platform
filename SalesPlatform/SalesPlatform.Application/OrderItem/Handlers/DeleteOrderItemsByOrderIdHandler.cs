using SalesPlatform.Application.Order;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order.Helpers;
using SalesPlatform.Application.OrderItem.Commands;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class DeleteOrderItemsByOrderIdHandler(
        ICurrentUser currentUser, 
        IOrderItemRepository orderItemRepo,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : ICommandHandler<DeleteOrderItemsByOrderIdCommand>
    {
        public async Task Handle(DeleteOrderItemsByOrderIdCommand command)
        {
            var order = await orderRepo.GetById(command.OrderId)
                ?? throw new NotFoundException($"Order with Id = {command.OrderId} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                employeeRepo.IsManagedBy
            );

            await orderItemRepo.DeleteByOrderId(command.OrderId);

            // Items deleted, reevaluate total
            await OrderTotalCalculator.Calculate(
                command.OrderId,
                orderRepo,
                orderItemRepo
            );
        }
    }
}
