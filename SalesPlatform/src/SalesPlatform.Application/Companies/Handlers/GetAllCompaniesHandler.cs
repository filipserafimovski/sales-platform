using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Application.Companies.Queries;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class GetAllCompaniesHandler(
        ILogger<GetAllCompaniesHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetAllCompaniesQuery, PagedResult<CompanyDto>>
    {
        public async Task<PagedResult<CompanyDto>> Handle(
            GetAllCompaniesQuery query,
            CancellationToken cancellationToken
        )
        {
            logger.LogDebug(
                "List of all companies fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            var companies = await repository.Companies.GetAll(
                query.Page,
                query.PageSize,
                query.Search,
                cancellationToken,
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
