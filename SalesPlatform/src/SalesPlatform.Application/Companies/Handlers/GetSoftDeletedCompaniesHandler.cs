using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Application.Companies.Queries;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class GetSoftDeletedCompaniesHandler(
        ILogger<GetSoftDeletedCompaniesHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetSoftDeletedCompaniesQuery, PagedResult<CompanyDto>>
    {
        public async Task<PagedResult<CompanyDto>> Handle(
            GetSoftDeletedCompaniesQuery query,
            CancellationToken cancellationToken
        )
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            logger.LogDebug(
                "Deleted companies fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            var companies = await repository.Companies.GetAll(
                query.Page,
                query.PageSize,
                query.Search,
                cancellationToken,
                deletedOnly: true,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );

            return new PagedResult<CompanyDto>(
                companies.Items.Select(c => c.ToDto()).ToList(),
                companies.Page,
                companies.PageSize,
                companies.TotalCount
            );
        }
    }
}
