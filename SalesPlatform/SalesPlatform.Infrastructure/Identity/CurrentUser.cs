using Microsoft.AspNetCore.Http;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Infrastructure.Identity
{
    public class CurrentUser(IHttpContextAccessor httpContextAccessor, long employeeId, EmployeeRole role)
        : ICurrentUser
    {
        public long Id =>
            long.Parse(httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value ?? "0");

        public string? Email =>
            httpContextAccessor.HttpContext?.User?.Identity?.Name;

        public long EmployeeId { get; } = employeeId;
        public EmployeeRole Role { get; } = role;
    }
}