using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Queries;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetAllEmployeesHandler(ICurrentUser currentUser, IEmployeeRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IEmployeeRepository _repo = repo;

        public async Task<IReadOnlyList<Entities.Employee>> Handle(GetAllEmployeesQuery query)
        {
            EmployeeGuards.EnsureCanAccessList(_currentUser);

            if (_currentUser.Role is EmployeeRole.Admin)
            {
                return await _repo.GetAll();
            }

            return await _repo.GetByManagerId(_currentUser.EmployeeId);
        }
    }
}