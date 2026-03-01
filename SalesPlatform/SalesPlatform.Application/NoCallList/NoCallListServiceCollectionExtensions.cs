using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.NoCallList.Handlers;

namespace SalesPlatform.Application.NoCallList;

public static class NoCallListServiceCollectionExtensions
{
    public static IServiceCollection AddNoCallListHandlers(this IServiceCollection services)
    {
        services.AddScoped<AddNoCallListEntryHandler>();
        services.AddScoped<RemoveNoCallListEntryHandler>();
        services.AddScoped<CheckContactNoCallHandler>();
        services.AddScoped<CheckCompanyNoCallHandler>();

        return services;
    }
}