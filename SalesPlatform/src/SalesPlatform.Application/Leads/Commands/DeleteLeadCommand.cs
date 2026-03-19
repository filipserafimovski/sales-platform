using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Leads.Commands
{
    public record DeleteLeadCommand(long Id) : ICommand;
}
