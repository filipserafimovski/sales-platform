using SalesPlatform.Application.Lead.Handlers;
using Microsoft.Extensions.DependencyInjection;

namespace SalesPlatform.Application.Lead;

public static class LeadServiceCollectionExtensions
{
    public static IServiceCollection AddLeadHandlers(
        this IServiceCollection services
    )
    {
        services.AddScoped<CreateLeadHandler>();
        services.AddScoped<UpdateLeadStatusHandler>();
        services.AddScoped<DeleteLeadHandler>();
        services.AddScoped<GetLeadByIdHandler>();
        services.AddScoped<GetLeadsByContactIdHandler>();
        services.AddScoped<GetLeadsBySalesRepIdHandler>();

        return services;
    }
}