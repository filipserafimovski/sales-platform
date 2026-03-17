using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetOrderByIdHandler(
        ILogger<GetOrderByIdHandler> logger,
        ICurrentUser currentUser,
        IOrderRepository orderRepo,
        IEmployeeRepository employeeRepo
    ) : IQueryHandler<GetOrderByIdQuery, Order>
    {
        public async Task<Order> Handle(GetOrderByIdQuery query)
        {
            var order =
                await orderRepo.GetById(query.Id)
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");

            await OrderGuards.EnsureCanView(currentUser, order, employeeRepo.IsManagedBy);

            logger.LogInformation(
                "Order {OrderId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return order;
        }
    }
}
