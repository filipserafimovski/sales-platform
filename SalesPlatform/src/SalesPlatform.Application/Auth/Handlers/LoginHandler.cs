using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Auth.Commands;

namespace SalesPlatform.Application.Auth.Handlers;

public class LoginHandler(
    ILogger<LoginHandler> logger,
    IRepository repository,
    IJwtTokenGenerator jwtGenerator
) : ICommandHandler<LoginCommand, string>
{
    public async Task<string> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var employee = await repository.Employees.GetByEmailWithPassword(
            command.Email,
            cancellationToken
        );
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
