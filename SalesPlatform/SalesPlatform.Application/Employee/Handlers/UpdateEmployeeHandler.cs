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

            var affectedRows = await repo.Update(new Domain.Entities.Employee
            {
                Name = command.Name,
                Email = command.Email,
                Role = command.Role,
                ManagerId = command.ManagerId,
                CurrentProductId = command.CurrentProductId
            });

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with id {command.CurrentProductId} not found");
            }
        }
    }
}
