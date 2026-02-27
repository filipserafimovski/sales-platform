namespace SalesPlatform.Application.Analytics.DTOs;

public record RevenueBySalesManagerDto(
    long SalesManagerId,
    decimal Revenue
);