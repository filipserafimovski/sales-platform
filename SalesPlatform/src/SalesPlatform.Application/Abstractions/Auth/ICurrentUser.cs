using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions.Auth
{
    public interface ICurrentUser
    {
        long EmployeeId { get; }
        EmployeeRole Role { get; }
    }
}
