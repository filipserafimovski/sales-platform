namespace SalesPlatform.Application.Products.DTOs;

public record ProductDto(
    long Id,
    string Name,
    string? Description,
    decimal Price,
    DateTime CreatedAt
);
