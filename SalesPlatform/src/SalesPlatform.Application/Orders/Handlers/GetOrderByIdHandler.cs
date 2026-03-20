using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetOrderByIdHandler(
        ILogger<GetOrderByIdHandler> logger,
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderByIdQuery, OrderDto>
    {
        public async Task<OrderDto> Handle(
            GetOrderByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var order =
                await orderRepo.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                employeeRepo.IsManagedBy,
                cancellationToken
            );

            logger.LogInformation(
                "Order {OrderId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await orderRepo.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");
        }
    }
}
