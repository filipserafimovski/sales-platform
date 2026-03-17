using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Companies.DTOs;

public sealed record CompanyDto(long Id, string Name, CompanyIndustry Industry, DateTime CreatedAt);
