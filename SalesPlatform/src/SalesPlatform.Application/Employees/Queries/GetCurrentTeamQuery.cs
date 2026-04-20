using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetCurrentTeamQuery(int Page, int PageSize) : IQuery<PagedResult<EmployeeDto>>;
}
