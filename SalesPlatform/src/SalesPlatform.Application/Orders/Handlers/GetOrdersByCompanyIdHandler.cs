using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Queries;

namespace SalesPlatform.Application.Orders.Handlers
{
    public class GetOrdersByCompanyIdHandler(
        ILogger<GetOrdersByCompanyIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetOrdersByCompanyIdQuery, PagedResult<OrderDto>>
    {
        public async Task<PagedResult<OrderDto>> Handle(
            GetOrdersByCompanyIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var company = await repository.Companies.GetById(query.CompanyId, cancellationToken);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.CompanyId} not found");
            }

            OrderGuards.EnsureCanViewByCompany(currentUser);

            logger.LogInformation(
                "All orders for company {CompanyId} fetched by employee {EmployeeId}",
                query.CompanyId,
                currentUser.EmployeeId
            );

            return await repository.Orders.GetByCompanyId(
                query.CompanyId,
                query.Page,
                query.PageSize,
                cancellationToken,
                sortBy: query.SortBy,
                sortDirection: query.SortDirection
            );
        }
    }
}
