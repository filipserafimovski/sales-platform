using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.DTOs;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetEmployeeByIdQuery(long Id) : IQuery<EmployeeDto>;
}
