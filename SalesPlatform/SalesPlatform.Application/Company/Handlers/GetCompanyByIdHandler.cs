using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Company.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Company.Handlers
{
    public class GetCompanyByIdHandler(ICompanyRepository repo)
        : IQueryHandler<GetCompanyByIdQuery, Entities.Company>
    {
        public async Task<Entities.Company> Handle(GetCompanyByIdQuery query)
        {
            var company = await repo.GetById(query.Id);

            return company ?? throw new NotFoundException($"Company with Id = {query.Id} not found");
        }
    }

}
