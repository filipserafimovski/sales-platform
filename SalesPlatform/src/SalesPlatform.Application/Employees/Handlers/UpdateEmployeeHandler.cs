using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class UpdateEmployeeHandler(
        ILogger<UpdateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<UpdateEmployeeCommand>
    {
        public async Task Handle(UpdateEmployeeCommand command, CancellationToken cancellationToken)
        {
            EmployeeGuards.EnsureCanUpdate(currentUser);

            EmployeeValidator.Validate(command.Name, command.Email);

            var affectedRows = await repository.Employees.Update(
                new Domain.Entities.Employee
                {
                    Id = command.Id,
                    Name = command.Name,
                    Email = command.Email,
                    Role = command.Role,
                },
                cancellationToken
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
