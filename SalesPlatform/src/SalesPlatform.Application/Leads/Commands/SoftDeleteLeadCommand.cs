using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Leads.Commands
{
    public record SoftDeleteLeadCommand(long Id) : ICommand;
}
