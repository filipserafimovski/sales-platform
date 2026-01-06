using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Queries;

namespace SalesPlatform.Application.Product.Handlers
{
    public class GetAllProductsHandler(IProductRepository repo)
    {
        private readonly IProductRepository _repo = repo;

        public Task<IReadOnlyList<Entities.Product>> Handle(GetAllProductsQuery _)
        {
            return _repo.GetAll();
        }
    }
}
