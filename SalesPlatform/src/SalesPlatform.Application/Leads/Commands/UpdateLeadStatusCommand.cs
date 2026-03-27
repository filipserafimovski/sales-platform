using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Leads.Commands
{
    public record UpdateLeadStatusCommand(long Id, LeadStatus Status) : ICommand;
}
