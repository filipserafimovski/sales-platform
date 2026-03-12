using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Company.Handlers
{
    public class GetAllCompaniesHandler(ICompanyRepository repo)
        : IQueryHandler<GetAllCompaniesQuery, IReadOnlyList<Entities.Company>>
    {
        public Task<IReadOnlyList<Entities.Company>> Handle(GetAllCompaniesQuery _)
        {
            return repo.GetAll();
        }
    }
}
