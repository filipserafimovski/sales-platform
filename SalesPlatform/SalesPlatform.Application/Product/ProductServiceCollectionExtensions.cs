using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Product.Handlers;

namespace SalesPlatform.Application.Product;

public static class ProductServiceCollectionExtensions
{
    public static IServiceCollection AddProductHandlers(
        this IServiceCollection services)
    {
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<UpdateProductHandler>();
        services.AddScoped<DeleteProductHandler>();
        services.AddScoped<GetProductByIdHandler>();
        services.AddScoped<GetAllProductsHandler>();

        return services;
    }
}