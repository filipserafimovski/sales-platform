using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Configuration;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure.Identity;

public class JwtTokenGenerator(JwtOptions jwtOptions, ITenantContextAccessor tenantContextAccessor)
    : IJwtTokenGenerator
{
    public string Generate(Employee employee)
    {
        var claims = new List<Claim>
        {
            new("employeeId", employee.Id.ToString()),
            new(ClaimTypes.Role, employee.Role.ToString()),
        };

        var tenantSessionId = tenantContextAccessor.Current?.SessionId;
        if (!string.IsNullOrWhiteSpace(tenantSessionId))
        {
            claims.Add(new Claim(TenantConstants.SessionClaimType, tenantSessionId));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
