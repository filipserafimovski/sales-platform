using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.OrderItems.DTOs;
using SalesPlatform.Application.OrderItems.Queries;
using SalesPlatform.Application.Orders;

namespace SalesPlatform.Application.OrderItems.Handlers
{
    public class GetOrderItemsByOrderIdHandler(
        ILogger<GetOrderItemsByOrderIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetOrderItemsByOrderIdQuery, IReadOnlyList<OrderItemDto>>
    {
        public async Task<IReadOnlyList<OrderItemDto>> Handle(
            GetOrderItemsByOrderIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var order =
                await repository.Orders.GetById(query.OrderId, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {query.OrderId} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                repository.Employees.IsManagedBy,
                cancellationToken
            );

            logger.LogInformation(
                "Employee {EmployeeId} is fetching orderItems for order {OrderId}",
                currentUser.EmployeeId,
                query.OrderId
            );

            return await repository.OrderItems.GetByOrderId(query.OrderId, cancellationToken);
        }
    }
}
