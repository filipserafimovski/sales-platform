using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Queries;
using SalesPlatform.Domain.Repositories;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetAllEmployeesHandler(
        ILogger<GetAllEmployeesHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : IQueryHandler<GetAllEmployeesQuery, IReadOnlyList<Entities.Employee>>
    {
        public async Task<IReadOnlyList<Entities.Employee>> Handle(GetAllEmployeesQuery query)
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
