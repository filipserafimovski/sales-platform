using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.FollowUp.Commands;
using SalesPlatform.Application.FollowUp.Handlers;
using SalesPlatform.Application.FollowUp.Queries;

namespace SalesPlatform.Application.FollowUp;

public static class FollowUpServiceCollectionExtensions
{
    public static IServiceCollection AddFollowUpHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateFollowUpCommand, long>,
            CreateFollowUpHandler
        >();
        
        services.AddScoped<
            ICommandHandler<UpdateFollowUpCommand>,
            UpdateFollowUpHandler
        >();
        
        services.AddScoped<
            ICommandHandler<MarkFollowUpCompletedCommand>,
            MarkFollowUpCompletedHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteFollowUpCommand>,
            DeleteFollowUpHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetFollowUpByIdQuery, Domain.Entities.FollowUp?>,
            GetFollowUpByIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetFollowUpsByLeadIdQuery, IReadOnlyList<Domain.Entities.FollowUp>>,
            GetFollowUpsByLeadIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetPendingFollowUpsByEmployeeQuery, IReadOnlyList<Domain.Entities.FollowUp>>,
            GetPendingFollowUpsByEmployeeIdHandler
        >();

        return services;
    }
}