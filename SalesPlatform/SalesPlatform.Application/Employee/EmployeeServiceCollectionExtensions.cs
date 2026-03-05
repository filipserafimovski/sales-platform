using Microsoft.Extensions.DependencyInjection;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Employee.Handlers;
using SalesPlatform.Application.Employee.Queries;

namespace SalesPlatform.Application.Employee;

public static class EmployeeServiceCollectionExtensions
{
    public static IServiceCollection AddEmployeeHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateEmployeeCommand, long>,
            CreateEmployeeHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetEmployeeByIdQuery, Domain.Entities.Employee?>,
            GetEmployeeByIdHandler
        >();
        
        services.AddScoped<
            IQueryHandler<GetAllEmployeesQuery, IReadOnlyList<Domain.Entities.Employee>>,
            GetAllEmployeesHandler
        >();
        
        services.AddScoped<
            ICommandHandler<DeleteEmployeeCommand>,
            DeleteEmployeeHandler
        >();

        services.AddScoped<
            ICommandHandler<UpdateEmployeeCommand>,
            UpdateEmployeeHandler
        >();

        return services;
    }
}