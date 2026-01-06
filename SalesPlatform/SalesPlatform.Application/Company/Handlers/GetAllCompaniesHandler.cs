using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Company.Queries;

namespace SalesPlatform.Application.Company.Handlers
{
    public class GetAllCompaniesHandler(ICompanyRepository repo)
    {
        private readonly ICompanyRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Company>> Handle(GetAllCompaniesQuery query)
        {
            return _repo.GetAll();
        }
    }

}
