using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalesPlatform.Domain.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using SalesPlatform.Domain.Repositories;
using LoginRequest = SalesPlatform.API.Auth.LoginRequest;

namespace SalesPlatform.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    IEmployeeRepository employeeRepository,
    string jwtKey
) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request
    )
    {
        var employee = await employeeRepository.GetByEmail(request.Email);
        if (employee == null)
        {
            return Unauthorized("Invalid credentials.");
        }

        var valid = BCrypt.Net.BCrypt.Verify(request.Password, employee.PasswordHash);

        if (!valid)
        {
            return Unauthorized("Invalid credentials.");
        }

        var token = GenerateJwt(employee);

        return Ok(new { token });
    }

    private string GenerateJwt(Employee employee)
    {
        var claims = new[]
        {
            new Claim("employeeId", employee.Id.ToString()),
            new Claim(ClaimTypes.Role, employee.Role.ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)
        );

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}