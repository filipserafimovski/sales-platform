using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Product.Queries;

namespace SalesPlatform.Application.Product.Handlers
{
    public class GetProductByIdHandler(IProductRepository repo)
    {
        private readonly IProductRepository _repo = repo;

        public Task<Entities.Product?> Handle(GetProductByIdQuery query)
        {
            return _repo.GetById(query.Id);
        }
    }

}
