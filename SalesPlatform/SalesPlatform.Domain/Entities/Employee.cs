using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Domain.Entities
{
    public class Employee
    {
        public long Id { get; set; }
        public string Name { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public EmployeeRole Role { get; set; }
        public long? ManagerId { get; set; }
        public long? CurrentProductId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
