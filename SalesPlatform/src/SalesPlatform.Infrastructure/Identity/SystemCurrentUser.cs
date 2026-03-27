using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Infrastructure.Identity
{
    /// <summary>
    /// Provides a dummy system user for background jobs.
    /// </summary>
    public class SystemCurrentUser : ICurrentUser
    {
        public long EmployeeId => 0;
        public EmployeeRole Role => EmployeeRole.Admin;
    }
}
