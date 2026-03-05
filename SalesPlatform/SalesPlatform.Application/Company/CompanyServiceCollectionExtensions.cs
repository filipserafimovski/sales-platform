using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Application.Company.Handlers;
using SalesPlatform.Application.Company.Queries;

namespace SalesPlatform.Application.Company;

public static class CompanyServiceCollectionExtensions
{
    public static IServiceCollection AddCompanyHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateCompanyCommand, long>,
            CreateCompanyHandler
        >();
        
        services.AddScoped<
            ICommandHandler<UpdateCompanyCommand>,
            UpdateCompanyHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetCompanyByIdQuery, Domain.Entities.Company?>,
            GetCompanyByIdHandler>
        ();
        
        services.AddScoped<
            IQueryHandler<GetAllCompaniesQuery, IReadOnlyList<Domain.Entities.Company>>,
            GetAllCompaniesHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteCompanyCommand>,
            DeleteCompanyHandler
        >();

        return services;
    }
}