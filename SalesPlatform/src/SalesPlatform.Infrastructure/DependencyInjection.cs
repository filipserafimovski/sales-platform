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
using SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Contracts;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Persistence;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Services;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Startup;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => JwtOptions.FromEnvironment());
        var reviewerEnvironmentOptions = ReviewerEnvironmentOptions.FromEnvironment();
        services.TryAddSingleton(_ => reviewerEnvironmentOptions);
        services.TryAddSingleton(_ => SmtpOptions.FromEnvironment());

        services.AddSingleton(_ => new DbConnectionFactory());
        services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();
        services.AddSingleton<TenantRedisKeyFormatter>();
        services.AddSingleton<IDbConnectionFactory, TenantAwareDbConnectionFactory>();

        services.AddScoped(sp => new UnitOfWork(sp.GetRequiredService<IDbConnectionFactory>()));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());

        services.AddScoped<IRepository>(sp => new Repository(
            sp.GetRequiredService<UnitOfWork>(),
            sp.GetRequiredService<IDbConnectionFactory>()
        ));

        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddScoped<IBackgroundJobScheduler, BackgroundJobScheduler>();

        services.AddSingleton(RedisConnectionFactory.Create());
        services.AddSingleton<ICache, RedisCache>();

        services.AddSingleton<IDistributedLock, RedisDistributedLock>();
        services.AddSingleton<IReviewerSessionStore, ReviewerSessionStore>();
        services.AddSingleton<ReviewerSessionService>();
        services.AddSingleton<ReviewerDatabaseAdmin>();
        services.AddSingleton<ReviewerToolRunner>();
        services.AddSingleton<ReviewerEnvironmentProvisioningService>();
        services.AddSingleton<ReviewerEnvironmentCleanupService>();
        services.AddSingleton<TenantJobFilter>();
        services.AddHostedService<ReviewerControlPlaneInitializer>();

        services.AddHttpClient<ITurnstileVerifier, TurnstileVerifier>();

        services.AddScoped<IJobExecutor, JobExecutor>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
