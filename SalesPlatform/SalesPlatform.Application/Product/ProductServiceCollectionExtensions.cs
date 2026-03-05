using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Commands;
using SalesPlatform.Application.Product.Handlers;
using SalesPlatform.Application.Product.Queries;

namespace SalesPlatform.Application.Product;

public static class ProductServiceCollectionExtensions
{
    public static IServiceCollection AddProductHandlers(
        this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateProductCommand, long>,
            CreateProductHandler
        >();
        
        services.AddScoped<
            ICommandHandler<UpdateProductCommand>,
            UpdateProductHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteProductCommand>,
            DeleteProductHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetProductByIdQuery, Domain.Entities.Product?>,
            GetProductByIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetAllProductsQuery, IReadOnlyList<Domain.Entities.Product>>,   
            GetAllProductsHandler
        >();

        return services;
    }
}