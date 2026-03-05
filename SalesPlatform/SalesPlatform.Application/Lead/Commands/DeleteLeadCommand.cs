using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Lead.Commands
{
    public record DeleteLeadCommand(long Id) : ICommand;
}
