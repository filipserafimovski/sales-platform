using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Configuration;
using SalesPlatform.Infrastructure.Identity;
using SalesPlatform.Infrastructure.Tenancy;

namespace SalesPlatform.Infrastructure.Tests.Identity;

public class JwtTokenGeneratorTests
{
    [Test]
    public void Generate_DoesNotAddTenantClaim_WhenTenantContextIsMissing()
    {
        var accessor = new TenantContextAccessor();
        var generator = CreateGenerator(accessor);

        var token = generator.Generate(CreateEmployee());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Multiple(() =>
        {
            Assert.That(jwt.Claims.Single(x => x.Type == "employeeId").Value, Is.EqualTo("7"));
            Assert.That(
                jwt.Claims.Single(x => x.Type == ClaimTypes.Role).Value,
                Is.EqualTo(nameof(EmployeeRole.Admin))
            );
            Assert.That(jwt.Claims.Any(x => x.Type == TenantConstants.SessionClaimType), Is.False);
        });
    }

    [Test]
    public void Generate_AddsTenantClaim_WhenTenantContextExists()
    {
        var accessor = new TenantContextAccessor
        {
            Current = new TenantContext("session-7", "tenant_db", "tenant:session-7"),
        };
        var generator = CreateGenerator(accessor);

        var token = generator.Generate(CreateEmployee());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.That(
            jwt.Claims.Single(x => x.Type == TenantConstants.SessionClaimType).Value,
            Is.EqualTo("session-7")
        );
    }

    private static JwtTokenGenerator CreateGenerator(TenantContextAccessor accessor)
    {
        return new JwtTokenGenerator(
            new JwtOptions { Key = "0123456789abcdef0123456789abcdef" },
            accessor
        );
    }

    private static Employee CreateEmployee()
    {
        return new Employee
        {
            Id = 7,
            Name = "Admin User",
            Email = "admin@test.local",
            PasswordHash = "hash",
            Role = EmployeeRole.Admin,
            CreatedAt = DateTime.UtcNow,
        };
    }
}
