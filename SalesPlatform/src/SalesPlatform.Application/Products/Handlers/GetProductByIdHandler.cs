using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Queries;

namespace SalesPlatform.Application.Products.Handlers
{
    public class GetProductByIdHandler(IRepository repository)
        : IQueryHandler<GetProductByIdQuery, ProductDto>
    {
        public async Task<ProductDto> Handle(
            GetProductByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var product =
                await repository.Products.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Product with Id = {query.Id} not found");

            return product.ToDto();
        }
    }
}
