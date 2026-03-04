using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.FollowUp.Handlers;

namespace SalesPlatform.Application.FollowUp;

public static class FollowUpServiceCollectionExtensions
{
    public static IServiceCollection AddFollowUpHandlers(this IServiceCollection services)
    {
        services.AddScoped<CreateFollowUpHandler>();
        services.AddScoped<UpdateFollowUpHandler>();
        services.AddScoped<MarkFollowUpCompletedHandler>();
        services.AddScoped<DeleteFollowUpHandler>();
        services.AddScoped<GetFollowUpByIdHandler>();
        services.AddScoped<GetFollowUpsByLeadIdHandler>();
        services.AddScoped<GetPendingFollowUpsByEmployeeIdHandler>();

        return services;
    }
}