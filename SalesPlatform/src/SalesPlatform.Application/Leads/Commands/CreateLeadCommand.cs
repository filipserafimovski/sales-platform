using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.Commands
{
    public record CreateLeadCommand(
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
    ) : ICommand<long>;
}
