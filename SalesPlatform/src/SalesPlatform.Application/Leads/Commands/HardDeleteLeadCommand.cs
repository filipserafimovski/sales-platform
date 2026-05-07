using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Leads.Commands
{
    public record HardDeleteLeadCommand(long Id) : ICommand;
}
