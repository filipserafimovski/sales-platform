using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Auth.Commands;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Auth.Handlers;

public class LoginHandler(
    ILogger<LoginHandler> logger,
    IEmployeeRepository employeeRepository,
    IJwtTokenGenerator jwtGenerator
) : ICommandHandler<LoginCommand, string>
{
    public async Task<string> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetByEmail(command.Email, cancellationToken);
        if (employee == null)
        {
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        var valid = BCrypt.Net.BCrypt.Verify(command.Password, employee.PasswordHash);

        logger.LogInformation(
            "Login attempt by {CommandEmail} {result}",
            command.Email,
            valid ? "successful" : "unsuccessful"
        );

        return valid
            ? jwtGenerator.Generate(employee)
            : throw new UnauthorizedAccessException("Invalid credentials.");
    }
}
