using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class GetAllCompaniesHandler(
        ILogger<GetAllCompaniesHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : IQueryHandler<GetAllCompaniesQuery, IReadOnlyList<Company>>
    {
        public Task<IReadOnlyList<Company>> Handle(GetAllCompaniesQuery _)
        {
            logger.LogInformation(
                "List of all companies fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            return repo.GetAll();
        }
    }
}
