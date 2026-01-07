using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class DeleteEmployeeHandler(ICurrentUser currentUser, IEmployeeRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IEmployeeRepository _repo = repo;

        public async Task Handle(DeleteEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanDelete(_currentUser);

            var employee = await _repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"Employee with Id={command.Id} not found");

            await _repo.Delete(employee.Id);
        }
    }
}
