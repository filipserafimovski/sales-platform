using SalesPlatform.Domain.Enums;

namespace SalesPlatform.API.Requests;

public record CreateLeadRequest(
    string Name,
    string Email,
    string? Phone,
    string CompanyName,
    CompanyIndustry CompanyIndustry,
    DateTime InitialFollowUpDueAt,
    string? InitialFollowUpNotes,
    LeadStatus Status = LeadStatus.Contacted,
    long? SalesRepId = null,
    string? CompanyCustomIndustryName = null
);
