using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Entities
{
    public class Employee
    {
        public long Id { get; init; }
        public string Name { get; init; } = null!;
        public string Email { get; init; } = null!;
        public EmployeeRole Role { get; init; }
        public long? ManagerId { get; init; }
        public long? CurrentProductId { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
