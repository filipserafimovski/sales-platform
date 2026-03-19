using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Products;

public static class ProductMapper
{
    public static ProductDto ToDto(this Product product)
    {
        return new ProductDto(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.CreatedAt
        );
    }
}
