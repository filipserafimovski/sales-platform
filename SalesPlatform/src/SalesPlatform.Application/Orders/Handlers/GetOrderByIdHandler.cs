using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetOrderByIdHandler(
        ILogger<GetOrderByIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetOrderByIdQuery, OrderDto>
    {
        public async Task<OrderDto> Handle(
            GetOrderByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var order =
                await repository.Orders.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");

            await OrderGuards.EnsureCanView(
                currentUser,
                order,
                repository.Employees.IsManagedBy,
                cancellationToken
            );

            logger.LogInformation(
                "Order {OrderId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repository.Orders.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Order with Id = {query.Id} not found");
        }
    }
}
