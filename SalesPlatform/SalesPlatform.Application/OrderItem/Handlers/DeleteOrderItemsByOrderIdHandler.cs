using SalesPlatform.Application.Order;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItem.Commands;

namespace SalesPlatform.Application.OrderItem.Handlers
{
    public class DeleteOrderItemsByOrderIdHandler(
        ICurrentUser currentUser, 
        IUnitOfWork unitOfWork,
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

            await unitOfWork.BeginTransactionAsync();
            try
            {
                await orderItemRepo.DeleteByOrderId(command.OrderId);
                await orderRepo.UpdateTotalAmount(command.OrderId, 0);
            }
            catch
            {
                await unitOfWork.RollbackAsync();
                throw;
            }
        }
    }
}
