using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Analytics.Queries;

namespace SalesPlatform.Application.Analytics;

public static class AnalyticsServiceCollectionExtensions
{
    public static IServiceCollection AddAnalyticsHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            IQueryHandler<GetHighestGrossingProductsQuery, IReadOnlyList<HighestGrossingProductDto>>,
            GetHighestGrossingProductsHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetRevenueBySalesRepQuery, IReadOnlyList<RevenueBySalesRepDto>>,
            GetRevenueBySalesRepHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetRevenueBySalesManagerQuery, IReadOnlyList<RevenueBySalesManagerDto>>,
            GetRevenueBySalesManagerHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetRevenueByCompanyQuery, IReadOnlyList<RevenueByCompanyDto>>,
            GetRevenueByCompanyHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetRevenueByIndustryQuery, IReadOnlyList<RevenueByIndustryDto>>,
            GetRevenueByIndustryHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetDailyLoggedLeadsQuery, IReadOnlyList<DailyLoggedLeadsDto>>,
            GetDailyLoggedLeadsHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetMonthlyLoggedLeadsQuery, IReadOnlyList<MonthlyLoggedLeadsDto>>,
            GetMonthlyLoggedLeadsHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetAverageFollowUpsUntilDecisionQuery, decimal?>,
            GetAverageFollowUpsUntilDecisionHandler
        >();

        return services;
    }
}