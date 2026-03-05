using SalesPlatform.Application.Order.Handlers;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Order.Commands;
using SalesPlatform.Application.Order.Queries;

namespace SalesPlatform.Application.Order;

public static class OrderServiceCollectionExtensions
{
    public static IServiceCollection AddOrderHandlers(
        this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateOrderCommand, long>,
            CreateOrderHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetOrderByIdQuery, Domain.Entities.Order?>,
            GetOrderByIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetAllOrdersQuery, IReadOnlyList<Domain.Entities.Order>>,
            GetAllOrdersHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetOrdersByCompanyIdQuery, IReadOnlyList<Domain.Entities.Order>>,
            GetOrdersByCompanyIdHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteOrderCommand>,
            DeleteOrderHandler
        >();

        return services;
    }
}