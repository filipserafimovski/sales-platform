using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Queries;

namespace SalesPlatform.Application.Product.Handlers
{
    public class GetProductByIdHandler(IProductRepository repo)
        : IQueryHandler<GetProductByIdQuery, Entities.Product?>
    {
        public Task<Entities.Product?> Handle(GetProductByIdQuery query)
        {
            return repo.GetById(query.Id);
        }
    }

}
