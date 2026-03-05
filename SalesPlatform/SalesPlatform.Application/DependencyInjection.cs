using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Common.Messaging;

namespace SalesPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services
    )
    {
        services.RegisterHandlers();

        services.AddScoped<IDispatcher, Dispatcher>();

        return services;
    }
    
    private static IServiceCollection RegisterHandlers(
        this IServiceCollection services
    )
    {
        var assembly = Assembly.GetExecutingAssembly();

        var handlerInterfaces = new[]
        {
            typeof(ICommandHandler<>),
            typeof(ICommandHandler<,>),
            typeof(IQueryHandler<,>)
        };

        var types = assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false });

        foreach (var type in types)
        {
            var interfaces = type
                .GetInterfaces()
                .Where(i => 
                    i.IsGenericType &&
                    handlerInterfaces.Contains(i.GetGenericTypeDefinition())
                );

            foreach (var handlerInterface in interfaces)
            {
                services.AddScoped(handlerInterface, type);
            }
        }

        return services;
    }
}