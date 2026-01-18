using SalesPlatform.Domain.Validation;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class CreateEmployeeHandler(ICurrentUser currentUser, IEmployeeRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IEmployeeRepository _repo = repo;

        public async Task<long> Handle(CreateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanCreate(_currentUser);

            EmployeeValidator.Validate(
                command.Name,
                command.Email
            );

            var employee = new Entities.Employee
            {
                Name = command.Name,
                Email = command.Email,
                Role = command.Role,
                ManagerId = command.ManagerId,
                CurrentProductId = command.CurrentProductId,
                CreatedAt = DateTime.UtcNow
            };

            return await _repo.Create(employee);
        }
    }
}