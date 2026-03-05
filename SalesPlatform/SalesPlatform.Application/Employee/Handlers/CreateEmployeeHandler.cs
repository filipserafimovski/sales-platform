using SalesPlatform.Domain.Validation;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Employee.Commands;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class CreateEmployeeHandler(
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<CreateEmployeeCommand, long>
    {
        public async Task<long> Handle(CreateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanCreate(currentUser);

            EmployeeValidator.Validate(
                command.Name,
                command.Email
            );

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.Password);

            var employee = new Entities.Employee
            {
                Name = command.Name,
                Email = command.Email,
                PasswordHash = passwordHash,
                Role = command.Role,
                ManagerId = command.ManagerId,
                CurrentProductId = command.CurrentProductId,
                CreatedAt = DateTime.UtcNow
            };

            return await repo.Create(employee);
        }
    }
}