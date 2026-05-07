using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record CreateEmployeeRequest(
    string Name,
    string Email,
    string Password,
    EmployeeRole Role,
    long? ManagerId = null,
    long? CurrentProductId = null
);
