using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class UpdateEmployeeHandler(
        ILogger<UpdateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<UpdateEmployeeCommand>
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

            logger.LogInformation(
                "Employee {Id} updated by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
