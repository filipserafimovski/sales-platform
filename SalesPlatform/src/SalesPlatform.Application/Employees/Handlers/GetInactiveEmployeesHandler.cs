using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetInactiveEmployeesHandler(ICurrentUser currentUser, IRepository repository)
        : IQueryHandler<GetInactiveEmployeesQuery, PagedResult<EmployeeDto>>
    {
        public async Task<PagedResult<EmployeeDto>> Handle(
            GetInactiveEmployeesQuery query,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanDelete(currentUser);

            return await repository.Employees.GetAll(
                query.Page,
                query.PageSize,
                cancellationToken,
                query.Search,
                inactiveOnly: true,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );
        }
    }
}
