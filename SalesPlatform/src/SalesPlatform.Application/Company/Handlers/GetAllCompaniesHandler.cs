using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Company.Handlers
{
    public class GetAllCompaniesHandler(
        ILogger<GetAllCompaniesHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : IQueryHandler<GetAllCompaniesQuery, IReadOnlyList<Entities.Company>>
    {
        public Task<IReadOnlyList<Entities.Company>> Handle(GetAllCompaniesQuery _)
        {
            logger.LogInformation(
                "List of all companies fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            return repo.GetAll();
        }
    }
}
