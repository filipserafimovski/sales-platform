using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Product.Handlers
{
    public class GetAllProductsHandler(IProductRepository repo)
        : IQueryHandler<GetAllProductsQuery, IReadOnlyList<Entities.Product>>
    {
        public Task<IReadOnlyList<Entities.Product>> Handle(GetAllProductsQuery _)
        {
            return repo.GetAll();
        }
    }
}
