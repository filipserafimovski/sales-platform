namespace SalesPlatform.Application.Companies.DTOs;

public sealed record CompanyDto(
    long Id,
    string Name,
    string Industry,
    string? CustomIndustryName,
    DateTime CreatedAt
);
