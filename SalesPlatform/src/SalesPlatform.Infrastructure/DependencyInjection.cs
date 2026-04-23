using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Notifications;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Jobs.Helpers;
using SalesPlatform.Infrastructure.Configuration;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Jobs;
using SalesPlatform.Infrastructure.Locking;
using SalesPlatform.Infrastructure.Notifications;
using SalesPlatform.Infrastructure.Redis;

namespace SalesPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => JwtOptions.FromEnvironment());
        services.TryAddSingleton(_ => SmtpOptions.FromEnvironment());

        services.AddSingleton<IDbConnectionFactory>(_ => new DbConnectionFactory());

        services.AddScoped<IUnitOfWork>(sp =>
        {
            var factory = sp.GetRequiredService<IDbConnectionFactory>();
            return UnitOfWork.CreateAsync(factory).GetAwaiter().GetResult();
        });

        services.AddScoped<IRepository>(sp => new Repository(
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<IDbConnectionFactory>()
        ));

        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddScoped<IBackgroundJobScheduler, BackgroundJobScheduler>();

        services.AddSingleton(RedisConnectionFactory.Create());
        services.AddSingleton<ICache, RedisCache>();

        services.AddSingleton<IDistributedLock, RedisDistributedLock>();

        services.AddScoped<IJobExecutor, JobExecutor>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
