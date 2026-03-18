using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.DTOs;

public record LeadDto(
    long Id,
    long ContactId,
    string ContactName,
    string ContactEmail,
    string CompanyName,
    LeadStatus Status,
    DateTime CreatedAt,
    long SalesRepId
);
