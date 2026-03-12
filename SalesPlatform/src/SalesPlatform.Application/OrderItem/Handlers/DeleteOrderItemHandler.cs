using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Order;
using SalesPlatform.Application.OrderItem.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.OrderItem.Handlers;

public class DeleteOrderItemHandler(
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IOrderItemRepository orderItemRepo,
    IOrderRepository orderRepo,
    IEmployeeRepository employeeRepo
) : ICommandHandler<DeleteOrderItemCommand>
{
    public async Task Handle(DeleteOrderItemCommand command)
    {
        var orderItem =
            await orderItemRepo.GetById(command.Id)
            ?? throw new NotFoundException($"OrderItem with Id = {command.Id} not found");

        var order =
            await orderRepo.GetById(orderItem.OrderId)
            ?? throw new NotFoundException(
                $"Order referenced by OrderItem with Id = {command.Id} not found"
            );

        await OrderGuards.EnsureCanView(currentUser, order, employeeRepo.IsManagedBy);

        await unitOfWork.BeginTransactionAsync();
        try
        {
            await orderItemRepo.Delete(command.Id);
            await orderRepo.UpdateTotalAmount(order.Id, 0);
        }
        catch
        {
            await unitOfWork.RollbackAsync();
            throw;
        }
    }
}
