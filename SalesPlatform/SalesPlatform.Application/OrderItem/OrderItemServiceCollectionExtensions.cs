using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.OrderItem.Handlers;

namespace SalesPlatform.Application.OrderItem;

public static class OrderItemServiceCollectionExtensions
{
    public static IServiceCollection AddOrderItemHandlers(
        this IServiceCollection services)
    {
        services.AddScoped<CreateOrderItemHandler>();
        services.AddScoped<GetOrderItemsByOrderIdHandler>();
        services.AddScoped<DeleteOrderItemsByOrderIdHandler>();

        return services;
    }
}