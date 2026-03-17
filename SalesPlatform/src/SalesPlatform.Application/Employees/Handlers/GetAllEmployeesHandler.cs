using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetAllEmployeesHandler(
        ILogger<GetAllEmployeesHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : IQueryHandler<GetAllEmployeesQuery, IReadOnlyList<Employee>>
    {
        public async Task<IReadOnlyList<Employee>> Handle(GetAllEmployeesQuery query)
        {
            EmployeeGuards.EnsureCanAccessList(currentUser);

            if (currentUser.Role is EmployeeRole.Admin)
            {
                logger.LogInformation(
                    "Admin {EmployeeId} retrieved a list of all employees",
                    currentUser.EmployeeId
                );

                return await repo.GetAll();
            }

            logger.LogInformation(
                "Manager {EmployeeId} retrieved a list of his managed employees",
                currentUser.EmployeeId
            );

            return await repo.GetByManagerId(currentUser.EmployeeId);
        }
    }
}
