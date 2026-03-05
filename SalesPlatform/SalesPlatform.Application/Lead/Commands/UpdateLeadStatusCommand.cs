using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Lead.Commands
{
    public record UpdateLeadStatusCommand(
        long Id,
        LeadStatus Status
    ) : ICommand;
}
