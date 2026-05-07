namespace SalesPlatform.Application.Leads.DTOs;

public sealed record ContactLeadHistoryDto(
    long LeadId,
    long SalesRepId,
    string SalesRepName,
    DateTime CreatedAt,
    DateTime? LastCompletedFollowUpAt,
    bool IsWon
);
