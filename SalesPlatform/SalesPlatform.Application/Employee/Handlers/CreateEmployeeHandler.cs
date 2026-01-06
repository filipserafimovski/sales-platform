using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class CreateEmployeeHandler(IEmployeeRepository repo)
    {
        private readonly IEmployeeRepository _repo = repo;

        public async Task<long> Handle(CreateEmployeeCommand command)
        {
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