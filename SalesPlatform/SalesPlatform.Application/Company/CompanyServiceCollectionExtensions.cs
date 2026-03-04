using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Company.Handlers;

namespace SalesPlatform.Application.Company;

public static class CompanyServiceCollectionExtensions
{
    public static IServiceCollection AddCompanyHandlers(this IServiceCollection services)
    {
        services.AddScoped<CreateCompanyHandler>();
        services.AddScoped<UpdateCompanyHandler>();
        services.AddScoped<GetCompanyByIdHandler>();
        services.AddScoped<GetAllCompaniesHandler>();
        services.AddScoped<DeleteCompanyHandler>();

        return services;
    }
}