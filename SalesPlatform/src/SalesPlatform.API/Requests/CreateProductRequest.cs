namespace SalesPlatform.API.Requests;

public record CreateProductRequest(string Name, string? Description, decimal Price);
