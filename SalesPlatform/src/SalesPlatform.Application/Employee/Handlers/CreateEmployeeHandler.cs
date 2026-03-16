using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Commands;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Domain.Validation;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class CreateEmployeeHandler(
        ILogger<CreateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : ICommandHandler<CreateEmployeeCommand, long>
    {
        public async Task<long> Handle(CreateEmployeeCommand command)
        {
            EmployeeGuards.EnsureCanCreate(currentUser);

            EmployeeValidator.Validate(command.Name, command.Email);

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.Password);

            var employee = new Entities.Employee
            {
                Name = command.Name,
                Email = command.Email,
                PasswordHash = passwordHash,
                Role = command.Role,
                ManagerId = command.ManagerId,
                CurrentProductId = command.CurrentProductId,
                CreatedAt = DateTime.UtcNow,
            };

            try
            {
                var employeeId = await repo.Create(employee);

                logger.LogInformation("Employee {Email} successfully created", command.Email);

                return employeeId;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateEmployee failed for {EmployeeEmail}", command.Email);

                throw;
            }
        }
    }
}
