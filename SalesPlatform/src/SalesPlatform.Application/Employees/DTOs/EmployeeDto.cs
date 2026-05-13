using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.DTOs;

public sealed class EmployeeDto
{
    public long Id { get; init; }
    public string Name { get; init; } = null!;
    public string Email { get; init; } = null!;
    public EmployeeRole Role { get; init; }
    public long? ManagerId { get; init; }
    public string ManagerName { get; init; } = null!;
    public long? CurrentProductId { get; init; }
    public string CurrentProductName { get; init; } = null!;
    public DateTime CreatedAt { get; init; }
}
