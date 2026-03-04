using SalesPlatform.Domain.Repositories;
using SalesPlatform.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services
    )
    {
        // Connection Factory
        services.AddSingleton<IDbConnectionFactory>(_ =>
            new DbConnectionFactory("SALESPLATFORM_DEFAULT_CONNECTION"));

        // UnitOfWork (scoped per request)
        services.AddScoped<IUnitOfWork>(sp =>
        {
            var factory = sp.GetRequiredService<IDbConnectionFactory>();
            return UnitOfWork.CreateAsync(factory)
                .GetAwaiter()
                .GetResult();
        });

        // Repositories
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IFollowUpRepository, FollowUpRepository>();
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<INoCallListRepository, NoCallListRepository>();
        services.AddScoped<IOrderItemRepository, OrderItemRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();

        return services;
    }
}