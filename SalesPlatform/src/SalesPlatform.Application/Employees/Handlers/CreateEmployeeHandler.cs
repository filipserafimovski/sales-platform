using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class CreateEmployeeHandler(
        ILogger<CreateEmployeeHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : ICommandHandler<CreateEmployeeCommand, long>
    {
        public async Task<long> Handle(
            CreateEmployeeCommand command,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanCreate(currentUser);

            EmployeeValidator.Validate(command.Name, command.Email, command.Password);

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.Password);

            var employee = new Employee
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
                var employeeId = await repository.Employees.Create(employee, cancellationToken);

                await HandlerHelpers.InvalidateCachedEmployeeCollections(
                    cache,
                    cancellationToken,
                    command.ManagerId is not null ? [command.ManagerId.Value] : [],
                    true
                );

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
