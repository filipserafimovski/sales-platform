using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Product.Queries;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Product.Handlers
{
    public class GetProductByIdHandler(IProductRepository repo)
        : IQueryHandler<GetProductByIdQuery, Entities.Product>
    {
        public async Task<Entities.Product> Handle(GetProductByIdQuery query)
        {
            var product = await repo.GetById(query.Id);
            return product
                ?? throw new NotFoundException($"Product with Id = {query.Id} not found");
        }
    }
}
