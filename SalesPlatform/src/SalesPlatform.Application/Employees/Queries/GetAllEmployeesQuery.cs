using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetAllEmployeesQuery(
        int Page,
        int PageSize,
        string? Search = null,
        long? ManagerId = null,
        EmployeeRole? Role = null,
        string? SortBy = null,
        SortDirection SortDirection = SortDirection.Desc
    ) : IQuery<PagedResult<EmployeeDto>>;
}
