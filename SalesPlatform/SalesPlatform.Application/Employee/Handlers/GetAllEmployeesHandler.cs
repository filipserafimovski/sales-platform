using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Queries;
using SalesPlatform.Domain.Repositories;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetAllEmployeesHandler(ICurrentUser currentUser, IEmployeeRepository repo)
        : IQueryHandler<GetAllEmployeesQuery, IReadOnlyList<Entities.Employee>>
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
