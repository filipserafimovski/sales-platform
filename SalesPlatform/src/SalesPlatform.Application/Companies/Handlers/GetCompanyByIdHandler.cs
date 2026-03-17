using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Application.Companies.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class GetCompanyByIdHandler(
        ILogger<GetCompanyByIdHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : IQueryHandler<GetCompanyByIdQuery, CompanyDto>
    {
        public async Task<CompanyDto> Handle(GetCompanyByIdQuery query)
        {
            var company = await repo.GetById(query.Id);
            if (company == null)
            {
                throw new NotFoundException($"Company with Id = {query.Id} not found");
            }

            logger.LogInformation(
                "Company {CompanyId} fetched by employee {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return company;
        }
    }
}
