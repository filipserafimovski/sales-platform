using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;

namespace SalesPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Connection Factory
        services.AddSingleton<IDbConnectionFactory>(_ => new DbConnectionFactory(
            "SALESPLATFORM_DEFAULT_CONNECTION"
        ));

        // UnitOfWork (scoped per request)
        services.AddScoped<IUnitOfWork>(sp =>
        {
            var factory = sp.GetRequiredService<IDbConnectionFactory>();
            return UnitOfWork.CreateAsync(factory).GetAwaiter().GetResult();
        });

        // Repositories
        services.AddScoped<IRepository>(sp => new Repository(
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<IDbConnectionFactory>()
        ));

        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddScoped<IBackgroundJobScheduler, BackgroundJobScheduler>();

        return services;
    }
}
