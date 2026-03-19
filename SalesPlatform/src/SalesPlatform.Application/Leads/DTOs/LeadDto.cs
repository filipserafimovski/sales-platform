using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.DTOs;

public record LeadDto(
    long Id,
    string ContactName,
    string ContactEmail,
    string CompanyName,
    string Status,
    DateTime CreatedAt,
    string SalesRepName
);
