using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class UpdateEmployeeHandler(ICurrentUser currentUser, IEmployeeRepository repo)
        : ICommandHandler<UpdateEmployeeCommand>
    {
        public async Task Handle(UpdateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.Update(
                new Domain.Entities.Employee
                {
                    Name = command.Name,
                    Email = command.Email,
                    Role = command.Role,
                }
            );

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Employee with Id = {command.Id} not found");
            }
        }
    }
}
