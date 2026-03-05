using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Queries;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetAllEmployeesHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : IQueryHandler<GetAllEmployeesQuery, IReadOnlyList<Entities.Employee>>
    {
        public async Task<IReadOnlyList<Entities.Employee>> Handle(GetAllEmployeesQuery query)
        {
            EmployeeGuards.EnsureCanAccessList(currentUser);

            if (currentUser.Role is EmployeeRole.Admin)
            {
                return await repo.GetAll();
            }

            return await repo.GetByManagerId(currentUser.EmployeeId);
        }
    }
}