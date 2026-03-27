using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Infrastructure.Identity;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly string _key =
        Environment.GetEnvironmentVariable("SALESPLATFORM_JWT_KEY")
        ?? throw new InvalidOperationException(
            "SALESPLATFORM_JWT_KEY environment variable is not set."
        );

    public string Generate(Employee employee)
    {
        var claims = new[]
        {
            new Claim("employeeId", employee.Id.ToString()),
            new Claim(ClaimTypes.Role, employee.Role.ToString()),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
