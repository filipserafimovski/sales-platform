using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Leads.Commands
{
    public record RestoreLeadCommand(long Id) : ICommand;
}
