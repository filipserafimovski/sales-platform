using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Employees.DTOs;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetAllEmployeesQuery() : IQuery<IReadOnlyList<EmployeeDto>>;
}
