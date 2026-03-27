using Microsoft.AspNetCore.Http;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Identity
{
    public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
    {
        public long EmployeeId
        {
            get
            {
                var claim = httpContextAccessor.HttpContext?.User.FindFirst("employeeId");

                return claim == null
                    ? throw new UnauthorizedAccessException("Missing employeeId claim.")
                    : long.Parse(claim.Value);
            }
        }

        public EmployeeRole Role
        {
            get
            {
                var claim = httpContextAccessor.HttpContext?.User.FindFirst(
                    System.Security.Claims.ClaimTypes.Role
                );

                return claim == null
                    ? throw new UnauthorizedAccessException("Missing role claim.")
                    : Enum.Parse<EmployeeRole>(claim.Value);
            }
        }
    }
}
