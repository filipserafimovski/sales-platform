using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Application.Companies.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class GetCompanyByIdHandler(
        ILogger<GetCompanyByIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetCompanyByIdQuery, CompanyDto>
    {
        public async Task<CompanyDto> Handle(
            GetCompanyByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var company = await repository.Companies.GetById(query.Id, cancellationToken);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.Id} not found");
            }

            logger.LogInformation(
                "Company {CompanyId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return company.ToDto();
        }
    }
}
