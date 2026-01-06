using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class UpdateEmployeeHandler(IEmployeeRepository repo)
    {
        private readonly IEmployeeRepository _repo = repo;

        public async Task Handle(UpdateEmployeeCommand command)
        {
            var employee = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Employee not found");

            employee.Name = command.Name;
            employee.Email = command.Email;
            employee.Role = command.Role;
            employee.ManagerId = command.ManagerId;
            employee.CurrentProductId = command.CurrentProductId;

            await _repo.Update(employee);
        }
    }
}
