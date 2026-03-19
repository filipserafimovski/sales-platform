using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetProductByIdHandler(IProductRepository repo)
        : IQueryHandler<GetProductByIdQuery, ProductDto>
    {
        public async Task<ProductDto> Handle(GetProductByIdQuery query)
        {
            var product =
                await repo.GetById(query.Id)
                ?? throw new NotFoundException($"Product with Id = {query.Id} not found");

            return product.ToDto();
        }
    }
}
