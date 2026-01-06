using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Lead.Commands
{
    public record CreateLeadCommand(
        long ContactId,
        long SalesRepId,
        LeadStatus Status
    );
}
