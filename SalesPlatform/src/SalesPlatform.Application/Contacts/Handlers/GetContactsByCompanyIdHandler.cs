using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Contacts.DTOs;
using SalesPlatform.Application.Contacts.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contacts.Handlers
{
    public class GetContactsByCompanyIdHandler(
        ILogger<GetContactsByCompanyIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetContactsByCompanyIdQuery, PagedResult<ContactDto>>
    {
        public async Task<PagedResult<ContactDto>> Handle(
            GetContactsByCompanyIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var company = await repository.Companies.GetById(query.CompanyId, cancellationToken);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.CompanyId} not found");
            }

            ContactGuards.EnsureCanReadDirectly(currentUser);

            logger.LogInformation(
                "Contacts in company {CompanyId} fetched by employee {EmployeeId}",
                query.CompanyId,
                currentUser.EmployeeId
            );

            return await repository.Contacts.GetByCompanyId(
                query.CompanyId,
                query.Page,
                query.PageSize,
                query.Search,
                cancellationToken,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );
        }
    }
}
