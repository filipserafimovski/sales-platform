using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetAllEmployeesHandler(
        ILogger<GetAllEmployeesHandler> logger,
        ICurrentUser currentUser,
        IRepository repository,
        ICache cache
    ) : IQueryHandler<GetAllEmployeesQuery, PagedResult<EmployeeDto>>
    {
        public async Task<PagedResult<EmployeeDto>> Handle(
            GetAllEmployeesQuery query,
            CancellationToken cancellationToken
        )
        {
            EmployeeGuards.EnsureCanAccessList(currentUser);

            var cacheKey =
                currentUser.Role is EmployeeRole.Admin
                    ? $"{CacheKeys.Employees.GetAll()}:p:{query.Page}:s:{query.PageSize}:q:{query.Search ?? string.Empty}:m:{query.ManagerId?.ToString() ?? string.Empty}:r:{query.Role?.ToString() ?? string.Empty}:sort:{query.SortBy ?? string.Empty}:{query.SortDirection}"
                    : $"{CacheKeys.Employees.GetAllManagedBy(currentUser.EmployeeId)}:p:{query.Page}:s:{query.PageSize}:q:{query.Search ?? string.Empty}:sort:{query.SortBy ?? string.Empty}:{query.SortDirection}";

            return await cache.GetOrSetAsync(
                cacheKey,
                async () =>
                {
                    if (currentUser.Role is EmployeeRole.Admin)
                    {
                        logger.LogInformation(
                            "Admin {EmployeeId} retrieved employees page {Page} with page size {PageSize}",
                            currentUser.EmployeeId,
                            query.Page,
                            query.PageSize
                        );

                        if (query.ManagerId.HasValue)
                        {
                            return await repository.Employees.GetByManagerId(
                                query.ManagerId.Value,
                                query.Page,
                                query.PageSize,
                                cancellationToken,
                                query.Search,
                                sortBy: query.SortBy,
                                sortDirection: query.SortDirection
                            );
                        }

                        return await repository.Employees.GetAll(
                            query.Page,
                            query.PageSize,
                            cancellationToken,
                            query.Search,
                            sortBy: query.SortBy,
                            sortDirection: query.SortDirection,
                            role: query.Role
                        );
                    }

                    logger.LogInformation(
                        "Manager {EmployeeId} retrieved managed employees page {Page} with page size {PageSize}",
                        currentUser.EmployeeId,
                        query.Page,
                        query.PageSize
                    );

                    return await repository.Employees.GetByManagerId(
                        currentUser.EmployeeId,
                        query.Page,
                        query.PageSize,
                        cancellationToken,
                        query.Search,
                        sortBy: query.SortBy,
                        sortDirection: query.SortDirection
                    );
                },
                TimeSpan.FromDays(30),
                cancellationToken
            );
        }
    }
}
