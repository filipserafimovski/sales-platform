using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Abstractions
{
    public interface ICurrentUser
    {
        long EmployeeId { get; }
        EmployeeRole Role { get; }
    }
}
