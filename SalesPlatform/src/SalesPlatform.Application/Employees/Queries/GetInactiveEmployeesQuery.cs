using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetInactiveEmployeesQuery(int Page, int PageSize, string? Search = null)
        : IQuery<PagedResult<EmployeeDto>>;
}
