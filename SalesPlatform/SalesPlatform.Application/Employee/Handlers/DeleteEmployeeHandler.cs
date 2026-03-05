using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class DeleteEmployeeHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<DeleteEmployeeCommand>
    {
        public async Task Handle(DeleteEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            var employee = await repo.GetById(command.Id) 
                ?? throw new InvalidOperationException($"Employee with Id={command.Id} not found");

            await repo.Delete(employee.Id);
        }
    }
}
