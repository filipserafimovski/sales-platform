using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetProductByIdHandler(IProductRepository repo)
        : IQueryHandler<GetProductByIdQuery, Product>
    {
        public async Task<Product> Handle(GetProductByIdQuery query)
        {
            var product = await repo.GetById(query.Id);
            return product
                ?? throw new NotFoundException($"Product with Id = {query.Id} not found");
        }
    }
}
