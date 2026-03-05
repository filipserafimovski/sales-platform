using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Company.Queries;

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
