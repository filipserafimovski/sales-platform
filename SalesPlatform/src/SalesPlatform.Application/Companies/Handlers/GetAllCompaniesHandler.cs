using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Companies.DTOs;
using SalesPlatform.Application.Companies.Queries;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class GetAllCompaniesHandler(
        ILogger<GetAllCompaniesHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetAllCompaniesQuery, IReadOnlyList<CompanyDto>>
    {
        public async Task<IReadOnlyList<CompanyDto>> Handle(
            GetAllCompaniesQuery _,
            CancellationToken cancellationToken
        )
        {
            logger.LogDebug(
                "List of all companies fetched by employee {EmployeeId}",
                currentUser.EmployeeId
            );

            var companies = await repository.Companies.GetAll(cancellationToken);

            return companies.Select(c => c.ToDto()).ToList();
        }
    }
}
