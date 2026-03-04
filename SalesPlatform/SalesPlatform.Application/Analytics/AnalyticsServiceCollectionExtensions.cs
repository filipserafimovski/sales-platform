using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Analytics.Handlers;

namespace SalesPlatform.Application.Analytics;

public static class AnalyticsServiceCollectionExtensions
{
    public static IServiceCollection AddAnalyticsHandlers(this IServiceCollection services)
    {
        services.AddScoped<GetHighestGrossingProductsHandler>();
        services.AddScoped<GetRevenueBySalesRepHandler>();
        services.AddScoped<GetRevenueBySalesManagerHandler>();
        services.AddScoped<GetRevenueByCompanyHandler>();
        services.AddScoped<GetRevenueByIndustryHandler>();
        services.AddScoped<GetDailyLoggedLeadsHandler>();
        services.AddScoped<GetMonthlyLoggedLeadsHandler>();
        services.AddScoped<GetAverageFollowUpsUntilDecisionHandler>();

        return services;
    }
}