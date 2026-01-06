using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class DeleteEmployeeHandler(IEmployeeRepository repo)
    {
        private readonly IEmployeeRepository _repo = repo;

        public async Task Handle(DeleteEmployeeCommand command)
        {
            var employee = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Employee not found");
            await _repo.Delete(employee.Id);
        }
    }
}
