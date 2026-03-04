using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Employee.Handlers;

namespace SalesPlatform.Application.Employee;

public static class EmployeeServiceCollectionExtensions
{
    public static IServiceCollection AddEmployeeHandlers(this IServiceCollection services)
    {
        services.AddScoped<CreateEmployeeHandler>();
        services.AddScoped<GetEmployeeByIdHandler>();
        services.AddScoped<GetAllEmployeesHandler>();
        services.AddScoped<DeleteEmployeeHandler>();

        return services;
    }
}