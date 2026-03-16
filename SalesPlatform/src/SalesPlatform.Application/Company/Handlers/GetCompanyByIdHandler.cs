using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Company.Handlers
{
    public class GetCompanyByIdHandler(
        ILogger<GetCompanyByIdHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : IQueryHandler<GetCompanyByIdQuery, Entities.Company>
    {
        public async Task<Entities.Company> Handle(GetCompanyByIdQuery query)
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
