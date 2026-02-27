namespace SalesPlatform.Application.Analytics.DTOs;

public record HighestGrossingProductDto(
    long ProductId,
    string ProductName,
    decimal Revenue
);