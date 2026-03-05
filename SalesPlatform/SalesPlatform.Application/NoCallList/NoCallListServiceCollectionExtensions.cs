using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.NoCallList.Handlers;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList;

public static class NoCallListServiceCollectionExtensions
{
    public static IServiceCollection AddNoCallListHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<AddNoCallListEntryCommand, long>,
            AddNoCallListEntryHandler
        >();
        
        services.AddScoped<
            ICommandHandler<RemoveNoCallListEntryCommand>,
            RemoveNoCallListEntryHandler
        >();
        
        services.AddScoped<
            IQueryHandler<CheckContactNoCallQuery, bool>,
            CheckContactNoCallHandler
        >();
        
        services.AddScoped<
            IQueryHandler<CheckCompanyNoCallQuery, bool>,
            CheckCompanyNoCallHandler
        >();

        return services;
    }
}