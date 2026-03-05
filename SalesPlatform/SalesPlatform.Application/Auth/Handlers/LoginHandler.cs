using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Auth.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Auth.Handlers;

public class LoginHandler(
    IEmployeeRepository employeeRepository,
    IJwtTokenGenerator jwtGenerator
) : ICommandHandler<LoginCommand, string>
{
    public async Task<string> Handle(LoginCommand command)
    {
        var employee = await employeeRepository.GetByEmail(command.Email);
        if (employee == null)
        {
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        var valid = BCrypt.Net.BCrypt.Verify(
            command.Password,
            employee.PasswordHash
        );

        return valid 
            ? jwtGenerator.Generate(employee) 
            : throw new UnauthorizedAccessException("Invalid credentials.");
    }
}