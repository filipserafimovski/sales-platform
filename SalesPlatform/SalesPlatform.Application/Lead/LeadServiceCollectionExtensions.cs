using SalesPlatform.Application.Lead.Handlers;
using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Lead.Commands;
using SalesPlatform.Application.Lead.Queries;

namespace SalesPlatform.Application.Lead;

public static class LeadServiceCollectionExtensions
{
    public static IServiceCollection AddLeadHandlers(
        this IServiceCollection services
    )
    {
        services.AddScoped<
            ICommandHandler<CreateLeadCommand, long>,
            CreateLeadHandler
        >();
        
        services.AddScoped<
            ICommandHandler<UpdateLeadStatusCommand>,
            UpdateLeadStatusHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteLeadCommand>,
            DeleteLeadHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetLeadByIdQuery, Domain.Entities.Lead?>,
            GetLeadByIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetLeadsByContactIdQuery, IReadOnlyList<Domain.Entities.Lead>>,
            GetLeadsByContactIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetLeadsBySalesRepIdQuery, IReadOnlyList<Domain.Entities.Lead>>,
            GetLeadsBySalesRepIdHandler
        >();

        return services;
    }
}