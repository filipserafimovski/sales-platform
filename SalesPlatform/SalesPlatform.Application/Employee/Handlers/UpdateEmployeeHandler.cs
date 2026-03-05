using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class UpdateEmployeeHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<UpdateEmployeeCommand>
    {
        public async Task Handle(UpdateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var employee = await repo.GetById(command.Id) 
                ?? throw new NotFoundException($"Employee with Id = {command.Id} not found");

            employee.Name = command.Name;
            employee.Email = command.Email;
            employee.Role = command.Role;
            employee.ManagerId = command.ManagerId;
            employee.CurrentProductId = command.CurrentProductId;

            await repo.Update(employee);
        }
    }
}
