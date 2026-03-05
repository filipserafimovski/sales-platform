using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Company.Queries;

namespace SalesPlatform.Application.Company.Handlers
{
    public class GetCompanyByIdHandler(ICompanyRepository repo)
        : IQueryHandler<GetCompanyByIdQuery, Entities.Company?>
    {
        public Task<Entities.Company?> Handle(GetCompanyByIdQuery query)
        {
            return repo.GetById(query.Id);
        }
    }

}
