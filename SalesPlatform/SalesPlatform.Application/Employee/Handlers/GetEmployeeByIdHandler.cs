using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Queries;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetEmployeeByIdHandler(ICurrentUser currentUser, IEmployeeRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IEmployeeRepository _repo = repo;

        public async Task<Entities.Employee?> Handle(GetEmployeeByIdQuery query)
        {
            var employee = await _repo.GetById(query.Id) 
                ?? throw new InvalidOperationException($"Employee with Id={query.Id} not found");

            EmployeeGuards.EnsureCanRead(_currentUser, employee);

            return employee;
        }
    }
}