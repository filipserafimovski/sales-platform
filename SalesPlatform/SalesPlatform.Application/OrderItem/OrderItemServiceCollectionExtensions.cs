using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.OrderItem.Commands;
using SalesPlatform.Application.OrderItem.Handlers;
using SalesPlatform.Application.OrderItem.Queries;

namespace SalesPlatform.Application.OrderItem;

public static class OrderItemServiceCollectionExtensions
{
    public static IServiceCollection AddOrderItemHandlers(
        this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateOrderItemCommand, long>,
            CreateOrderItemHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetOrderItemsByOrderIdQuery, IReadOnlyList<Domain.Entities.OrderItem>>,
            GetOrderItemsByOrderIdHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteOrderItemsByOrderIdCommand>,
            DeleteOrderItemsByOrderIdHandler
        >();

        return services;
    }
}