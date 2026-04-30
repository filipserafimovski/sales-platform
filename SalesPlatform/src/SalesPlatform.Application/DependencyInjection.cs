using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Analytics;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.CQRS;

namespace SalesPlatform.Application;

public static class DependencyInjection
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => ActivityReportOptions.FromEnvironment());
        services.TryAddSingleton(_ => BusinessPolicyOptions.FromEnvironment());
        services.RegisterHandlers();

        services.RegisterJobs();

        services.AddScoped<IDispatcher, Dispatcher>();
    }

    private static void RegisterHandlers(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        var handlerInterfaces = new[]
        {
            typeof(ICommandHandler<>),
            typeof(ICommandHandler<,>),
            typeof(IQueryHandler<,>),
        };

        var types = assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false });

        foreach (var type in types)
        {
            var interfaces = type.GetInterfaces()
                .Where(i =>
                    i.IsGenericType && handlerInterfaces.Contains(i.GetGenericTypeDefinition())
                );

            foreach (var handlerInterface in interfaces)
            {
                services.AddScoped(handlerInterface, type);
            }
        }
    }

    private static void RegisterJobs(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var jobInterface = typeof(IBackgroundJob);

        var types = assembly
            .GetTypes()
            .Where(t =>
                t is { IsClass: true, IsAbstract: false } && jobInterface.IsAssignableFrom(t)
            );

        foreach (var type in types)
        {
            services.AddScoped(type);
        }
    }
}
