using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Employees.Handlers
{
    public sealed class GetCurrentTeamHandler(
        ILogger<GetCurrentTeamHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetCurrentTeamQuery, PagedResult<EmployeeDto>>
    {
        public async Task<PagedResult<EmployeeDto>> Handle(
            GetCurrentTeamQuery query,
            CancellationToken cancellationToken
        )
        {
            switch (currentUser.Role)
            {
                case EmployeeRole.Admin:
                    logger.LogInformation(
                        "Admin {EmployeeId} fetched their current team",
                        currentUser.EmployeeId
                    );
                    return await repository.Employees.GetAll(
                        query.Page,
                        query.PageSize,
                        cancellationToken
                    );

                case EmployeeRole.SalesManager:
                    logger.LogInformation(
                        "Manager {EmployeeId} fetched their managed team",
                        currentUser.EmployeeId
                    );
                    return await repository.Employees.GetByManagerId(
                        currentUser.EmployeeId,
                        query.Page,
                        query.PageSize,
                        cancellationToken
                    );

                case EmployeeRole.SalesRep:
                {
                    var employee = await repository.Employees.GetById(
                        currentUser.EmployeeId,
                        cancellationToken
                    );

                    if (employee?.ManagerId is null)
                    {
                        return new PagedResult<EmployeeDto>([], query.Page, query.PageSize, 0);
                    }

                    logger.LogInformation(
                        "SalesRep {EmployeeId} fetched their peer team",
                        currentUser.EmployeeId
                    );

                    return await repository.Employees.GetByManagerId(
                        employee.ManagerId.Value,
                        query.Page,
                        query.PageSize,
                        cancellationToken
                    );
                }

                default:
                    return new PagedResult<EmployeeDto>([], query.Page, query.PageSize, 0);
            }
        }
    }
}
