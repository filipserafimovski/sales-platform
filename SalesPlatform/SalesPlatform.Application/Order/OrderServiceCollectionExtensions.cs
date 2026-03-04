using SalesPlatform.Application.Order.Handlers;
using Microsoft.Extensions.DependencyInjection;

namespace SalesPlatform.Application.Order;

public static class OrderServiceCollectionExtensions
{
    public static IServiceCollection AddOrderHandlers(
        this IServiceCollection services)
    {
        services.AddScoped<CreateOrderHandler>();
        services.AddScoped<GetOrderByIdHandler>();
        services.AddScoped<GetAllOrdersHandler>();
        services.AddScoped<GetOrdersByCompanyIdHandler>();
        services.AddScoped<DeleteOrderHandler>();

        return services;
    }
}