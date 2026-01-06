using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Company.Queries;

namespace SalesPlatform.Application.Company.Handlers
{

    public class GetCompanyByIdHandler(ICompanyRepository repo)
    {
        private readonly ICompanyRepository _repo = repo;

        public Task<Entities.Company?> Handle(GetCompanyByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }

}
