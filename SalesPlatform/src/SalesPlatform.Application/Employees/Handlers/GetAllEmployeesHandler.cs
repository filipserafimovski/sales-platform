using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetAllEmployeesHandler(
        ILogger<GetAllEmployeesHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetAllEmployeesQuery, IReadOnlyList<EmployeeDto>>
    {
        public async Task<IReadOnlyList<EmployeeDto>> Handle(
            GetAllEmployeesQuery query,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanAccessList(currentUser);

            if (currentUser.Role is EmployeeRole.Admin)
            {
                logger.LogInformation(
                    "Admin {EmployeeId} retrieved a list of all employees",
                    currentUser.EmployeeId
                );

                return await repository.Employees.GetAll(cancellationToken);
            }

            logger.LogInformation(
                "Manager {EmployeeId} retrieved a list of his managed employees",
                currentUser.EmployeeId
            );

            return await repository.Employees.GetByManagerId(
                currentUser.EmployeeId,
                cancellationToken
            );
        }
    }
}
